using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class PublicationSender(
    IRepository repository, IEstablishmentScope scope, IEmailSender email, IOptions<SiteOptions> site, TimeProvider clock)
    : BaseRepository(repository), IPublicationSender
{
    private const int BatchSize = 100;

    public async Task SendDueAsync(CancellationToken ct)
    {
        List<Due> batch;
        do
        {
            var now = clock.GetUtcNow();
            batch = await Repository.QueryAcrossEstablishments<Publication>()
                .Where(p => p.NextAttemptAt <= now)
                .OrderBy(p => p.NextAttemptAt)
                .ThenBy(p => p.Id)
                .Select(p => new Due(p.Id, p.EstablishmentId))
                .Take(BatchSize)
                .ToListAsync(ct);
            foreach (var due in batch)
            {
                await scope.RunAsync(due.EstablishmentId, () => SendAsync(due.Id, ct));
            }
        }
        while (batch.Count == BatchSize);
    }

    private async Task<bool> SendAsync(Guid id, CancellationToken ct)
    {
        // Relu ici : une personne a pu agir, ou une autre instance a pu le prendre, depuis la liste.
        var publication = await Repository.Track<Publication>().SingleAsync(p => p.Id == id, ct);
        if (publication.NextAttemptAt is not { } dueAt || dueAt > clock.GetUtcNow())
        {
            return false;
        }

        var facts = await Repository.Query<Publication>()
            .Where(p => p.Id == id)
            .Select(p => new Facts(
                p.Release.Status == ReleaseStatus.Published && p.Case.Stage == CaseStage.Active,
                p.Establishment.Status == EstablishmentStatus.Active,
                p.Establishment.Email,
                p.Establishment.MediaMessage,
                p.Release.Content,
                p.Case.CaseType.Family,
                p.Release.PublishedAt!.Value,
                p.Case.PublicCode!))
            .SingleAsync(ct);
        var isRemoval = publication.State == DeliveryState.Done;
        if (isRemoval ? facts.IsOnline : !facts.IsOnline || !facts.IsActive)
        {
            Cancel(publication, isRemoval);
            return await Repository.SaveAsync(ct) == SaveOutcome.Saved;
        }

        // L'essai est compté avant l'envoi : un arrêt au mauvais moment ne provoque pas un envoi sans fin,
        // et deux instances ne prennent pas le même e-mail.
        var isLastAttempt = RetryDelays.IsLast(publication.Attempts);
        publication.NextAttemptAt = clock.GetUtcNow() + RetryDelays.After(publication.Attempts);
        publication.Attempts++;
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return false;
        }

        var previous = isRemoval ? [] : await FindPreviousAsync(publication, ct);
        var message = isRemoval
            ? MediaEmails.Stop(
                publication.MediaEmail!, facts.Email, facts.Content.EstablishmentName, facts.Content.Reference, publication.DoneAt!.Value)
            : MediaEmails.Release(
                publication.MediaEmail!,
                facts.Email,
                facts.Message,
                new Poster(facts.Content, facts.Family, facts.PublishedAt, site.Value.ReleaseUrl(facts.PublicCode)),
                previous.Select(p => p.DoneAt).Max());
        var isSent = await email.SendAsync(message, ct);
        if (isSent || isLastAttempt)
        {
            Conclude(publication, isRemoval, isSent, previous);
            await Repository.SaveAsync(ct);
        }

        return isSent;
    }

    private static void Cancel(Publication publication, bool isRemoval)
    {
        publication.NextAttemptAt = null;
        if (isRemoval)
        {
            // Le dossier a repris : l'avis envoyé est de nouveau valable.
            publication.RemovalState = null;
        }
        else
        {
            publication.State = DeliveryState.Cancelled;
        }
    }

    private void Conclude(Publication publication, bool isRemoval, bool isSent, List<Publication> previous)
    {
        var now = clock.GetUtcNow();
        var state = isSent ? DeliveryState.Done : DeliveryState.Failed;
        publication.NextAttemptAt = null;
        if (isRemoval)
        {
            publication.RemovalState = state;
            publication.RemovedAt = isSent ? now : null;
            return;
        }

        publication.State = state;
        if (!isSent)
        {
            return;
        }

        publication.DoneAt = now;
        foreach (var replaced in previous)
        {
            replaced.RemovalState = DeliveryState.Done;
            replaced.RemovedAt = now;
            replaced.NextAttemptAt = null;
        }
    }

    /// <summary>Versions précédentes reçues par le même média : le nouvel e-mail les remplace.</summary>
    private Task<List<Publication>> FindPreviousAsync(Publication publication, CancellationToken ct)
        => Repository.Track<Publication>()
            .Where(p => p.CaseId == publication.CaseId
                && p.ReleaseId != publication.ReleaseId
                && p.MediaEmail == publication.MediaEmail
                && p.State == DeliveryState.Done
                && (p.RemovalState == null || p.RemovalState != DeliveryState.Done))
            .ToListAsync(ct);

    private sealed record Due(Guid Id, Guid EstablishmentId);

    private sealed record Facts(
        bool IsOnline,
        bool IsActive,
        string Email,
        string? Message,
        ReleaseContent Content,
        CaseFamily Family,
        DateTimeOffset PublishedAt,
        string PublicCode);
}
