using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class ChannelService(
    IRepository repository, ICurrentUserService currentUser, NotificationSignal signal, IOptions<SiteOptions> site, TimeProvider clock)
    : BaseRepository(repository), IChannelService
{
    public async Task<ApiResponse<CaseChannelsDto>> GetAsync(Guid caseId, CancellationToken ct)
    {
        if (!await Repository.Query<Case>().AnyAsync(c => c.Id == caseId, ct))
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        var publications = await Repository.Query<Publication>()
            .Where(p => p.CaseId == caseId)
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.MediaName)
            .ThenBy(p => p.Id)
            .Select(PublicationExtensions.ToDto(Repository.Query<User>()))
            .ToListAsync(ct);
        return ApiResponse<CaseChannelsDto>.Ok(new CaseChannelsDto(publications, await ListMediaAsync(caseId, ct), await CountAsync(caseId, ct)));
    }

    public async Task<ApiResponse<PosterFile>> GetPosterAsync(Guid caseId, CancellationToken ct)
    {
        if (await FindOnlineAsync(caseId, ct) is not { } online)
        {
            var exists = await Repository.Query<Case>().AnyAsync(c => c.Id == caseId, ct);
            return ApiResponse<PosterFile>.Fail(exists ? CaseErrorCodes.NotOnline : CaseErrorCodes.NotFound);
        }

        var url = site.Value.ReleaseUrl(online.PublicCode);
        var poster = PosterRenderer.Render(new Poster(online.Content, online.Family, online.PublishedAt, url));
        return ApiResponse<PosterFile>.Ok(new PosterFile(PosterRenderer.FileName(online.Content.Reference), poster));
    }

    public async Task<ApiResponse<CaseChannelsDto>> ConfirmAsync(Guid caseId, Channel channel, CancellationToken ct)
    {
        if (channel == Channel.Media)
        {
            return Fail(CommonErrorCodes.InvalidRequest);
        }

        if (await FindOnlineAsync(caseId, ct) is not { } online)
        {
            return Fail(CaseErrorCodes.NotOnline);
        }

        if (!await Repository.Query<Publication>().Current().AnyAsync(p => p.ReleaseId == online.Id && p.Channel == channel, ct))
        {
            Repository.Add(new Publication
            {
                CaseId = caseId,
                ReleaseId = online.Id,
                Channel = channel,
                State = DeliveryState.Done,
                DoneAt = clock.GetUtcNow(),
            });
        }

        return await FinishAsync(caseId, ct);
    }

    public async Task<ApiResponse<CaseChannelsDto>> SendToMediaAsync(Guid caseId, SendToMediaRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await FindOnlineAsync(caseId, ct) is not { } online)
        {
            return Fail(CaseErrorCodes.NotOnline);
        }

        var ids = request.ContactIds.Distinct().ToList();
        var contacts = await Repository.Query<MediaContact>().Where(m => ids.Contains(m.Id)).ToListAsync(ct);
        if (contacts.Count != ids.Count)
        {
            return Fail(MediaContactErrorCodes.NotFound);
        }

        var served = await ListServed(online.Id).Select(p => p.MediaEmail!).ToListAsync(ct);
        Prepare(caseId, online.Id, contacts.Where(m => !served.Contains(m.Email)));

        // Doublon refusé par la base : un collègue vient d'envoyer à l'un de ces médias, et rien n'est parti d'ici.
        return await FinishAsync(caseId, ct, isDuplicateDone: false);
    }

    public async Task<ApiResponse<CaseChannelsDto>> RetryAsync(Guid caseId, Guid publicationId, CancellationToken ct)
    {
        if (await FindAsync(caseId, publicationId, ct) is not { } publication)
        {
            return Fail(PublicationErrorCodes.NotFound);
        }

        if (publication is not { State: DeliveryState.Failed, RemovalState: null })
        {
            // Demande renvoyée après une réponse perdue : l'envoi est déjà reparti.
            return publication.State == DeliveryState.Pending ? await GetAsync(caseId, ct) : Fail(PublicationErrorCodes.NotFailed);
        }

        if (await FindOnlineAsync(caseId, ct) is not { } online || online.Id != publication.ReleaseId)
        {
            return Fail(CaseErrorCodes.NotOnline);
        }

        publication.State = DeliveryState.Pending;
        Schedule(publication);
        return await FinishAsync(caseId, ct);
    }

    public async Task<ApiResponse<CaseChannelsDto>> RemoveAsync(Guid caseId, Guid publicationId, CancellationToken ct)
    {
        if (await FindAsync(caseId, publicationId, ct) is not { } publication)
        {
            return Fail(PublicationErrorCodes.NotFound);
        }

        if (publication.RemovalState == DeliveryState.Done)
        {
            return await GetAsync(caseId, ct);
        }

        var isRemovable = publication.State == DeliveryState.Failed
            || await Repository.Query<Publication>().ToRemove().AnyAsync(p => p.Id == publicationId, ct);
        if (!isRemovable)
        {
            return Fail(PublicationErrorCodes.NotRemovable);
        }

        publication.RemovalState = DeliveryState.Done;
        publication.RemovedAt = clock.GetUtcNow();
        publication.NextAttemptAt = null;
        return await FinishAsync(caseId, ct);
    }

    public async Task<ApiResponse<CaseChannelsDto>> StopMediaAsync(Guid caseId, CancellationToken ct)
    {
        // Un média qui a reçu la version en ligne, ou va la recevoir, ne reçoit pas une consigne contraire.
        var served = await FindOnlineAsync(caseId, ct) is { } online
            ? await ListServed(online.Id).Where(p => p.State != DeliveryState.Failed).Select(p => p.MediaEmail!).ToListAsync(ct)
            : [];
        var publications = await Repository.Track<Publication>()
            .ToRemove()
            .Where(p => p.CaseId == caseId && p.Channel == Channel.Media && p.RemovalState != DeliveryState.Pending)
            .ToListAsync(ct);
        foreach (var publication in publications.Where(p => !served.Contains(p.MediaEmail!)))
        {
            publication.RemovalState = DeliveryState.Pending;
            Schedule(publication);
        }

        return await FinishAsync(caseId, ct);
    }

    public async Task PrepareAllMediaAsync(ReleaseVersion release, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(release);
        Prepare(release.CaseId, release.Id, await Repository.Query<MediaContact>().ToListAsync(ct));
    }

    public void SendSoon() => signal.Raise();

    private static ApiResponse<CaseChannelsDto> Fail(string code) => ApiResponse<CaseChannelsDto>.Fail(code);

    private async Task<AudienceDto> CountAsync(Guid caseId, CancellationToken ct)
    {
        var counters = Repository.Query<PageCounter>().Where(c => c.CaseId == caseId);
        return new AudienceDto(
            await counters.Where(c => c.Kind == PageCountKind.View).SumAsync(c => c.Count, ct),
            await counters.Where(c => c.Kind != PageCountKind.View).SumAsync(c => c.Count, ct));
    }

    private void Prepare(Guid caseId, Guid releaseId, IEnumerable<MediaContact> contacts)
        => Repository.AddRange(contacts.Select(m => new Publication
        {
            CaseId = caseId,
            ReleaseId = releaseId,
            Channel = Channel.Media,
            MediaName = m.Name,
            MediaEmail = m.Email,
            State = DeliveryState.Pending,
            NextAttemptAt = clock.GetUtcNow(),
        }));

    private void Schedule(Publication publication)
    {
        publication.Attempts = 0;
        publication.NextAttemptAt = clock.GetUtcNow();
    }

    private Task<Publication?> FindAsync(Guid caseId, Guid id, CancellationToken ct)
        => Repository.Track<Publication>().SingleOrDefaultAsync(p => p.Id == id && p.CaseId == caseId, ct);

    private Task<Online?> FindOnlineAsync(Guid caseId, CancellationToken ct)
        => Repository.Query<ReleaseVersion>()
            .VisibleToPublic()
            .Where(v => v.CaseId == caseId)
            .Select(v => new Online(v.Id, v.Content, v.Case.CaseType.Family, v.PublishedAt!.Value, v.Case.PublicCode!))
            .SingleOrDefaultAsync(ct);

    private IQueryable<Publication> ListServed(Guid releaseId)
        => Repository.Query<Publication>().Current().Where(p => p.ReleaseId == releaseId && p.Channel == Channel.Media);

    private async Task<IReadOnlyList<MediaChoiceDto>> ListMediaAsync(Guid caseId, CancellationToken ct)
        => currentUser.Has(Permission.PublishReleases)
            ? await Repository.Query<MediaContact>()
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Id)
                .Select(m => new MediaChoiceDto(
                    m.Id,
                    m.Name,
                    Repository.Query<Publication>().Any(p =>
                        p.CaseId == caseId
                        && p.MediaEmail == m.Email
                        && p.Release.Status == ReleaseStatus.Published
                        && p.State != DeliveryState.Cancelled
                        && (p.RemovalState == null || p.RemovalState != DeliveryState.Done))))
                .ToListAsync(ct)
            : [];

    /// <param name="isDuplicateDone">Un doublon refusé par la base veut dire que la même demande vient d'aboutir ailleurs.</param>
    private async Task<ApiResponse<CaseChannelsDto>> FinishAsync(Guid caseId, CancellationToken ct, bool isDuplicateDone = true)
    {
        var outcome = await Repository.SaveAsync(ct);
        if (outcome == SaveOutcome.ConcurrentUpdate || (outcome == SaveOutcome.UniqueViolation && !isDuplicateDone))
        {
            return Fail(CommonErrorCodes.ConcurrentUpdate);
        }

        SendSoon();
        return await GetAsync(caseId, ct);
    }

    private sealed record Online(Guid Id, ReleaseContent Content, CaseFamily Family, DateTimeOffset PublishedAt, string PublicCode);
}
