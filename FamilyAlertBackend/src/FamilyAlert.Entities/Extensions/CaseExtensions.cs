using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities.Extensions;

/// <summary>Un dossier avec ce qu'il faut pour composer son avis.</summary>
public sealed record CaseSheet(
    Guid Id,
    string Reference,
    CaseSheetTypeDto Type,
    string TitleTemplate,
    string BodyTemplate,
    PersonInfoDto Person,
    string? AdjustedTitle,
    string? AdjustedBody,
    string? AdjustedFrom,
    string? PublicCode,
    CaseStage Stage,
    IReadOnlyList<ClosureReason> ClosureReasons,
    DateTimeOffset CreatedAt,
    Guid? CreatedBy,
    DateTimeOffset UpdatedAt,
    uint Version);

public static class CaseExtensions
{
    public static Expression<Func<Case, CaseListItemDto>> ToListItem { get; } = c => new CaseListItemDto(
        c.Id,
        c.Reference,
        c.CaseType.Name,
        c.CaseType.Family,
        c.Releases.Where(v => v.Number == c.VersionCount && v.Status != ReleaseStatus.Recalled)
            .Select(v => (ReleaseStatus?)v.Status).FirstOrDefault()
            ?? (c.Releases.Any(v => v.Status == ReleaseStatus.Published) ? ReleaseStatus.Published : ReleaseStatus.Draft),
        c.Stage == CaseStage.Active && c.Releases.Any(v => v.Status == ReleaseStatus.Published),
        c.Stage,
        c.Feedbacks.Count(f => (f.Status == FeedbackStatus.New || f.Status == FeedbackStatus.ToVerify)
            && (c.Stage != CaseStage.Closed || f.CreatedAt > c.StageChangedAt)),
        c.FullName,
        c.Nickname,
        c.Sex,
        c.AgeFrom,
        c.AgeTo,
        c.IsAgeEstimated,
        c.UpdatedAt);

    public static Expression<Func<Case, CaseSheet>> ToSheet { get; } = c => new CaseSheet(
        c.Id,
        c.Reference,
        new CaseSheetTypeDto(c.CaseTypeId, c.CaseType.Name, c.CaseType.Family, c.CaseType.Fields, c.CaseType.RequiredFields),
        c.CaseType.Title,
        c.CaseType.Body,
        new PersonInfoDto
        {
            FullName = c.FullName,
            Nickname = c.Nickname,
            Sex = c.Sex,
            AgeFrom = c.AgeFrom,
            AgeTo = c.AgeTo,
            IsAgeEstimated = c.IsAgeEstimated,
            BirthDate = c.BirthDate,
            Origin = c.Origin,
            AdmissionDate = c.AdmissionDate,
            CareEndDate = c.CareEndDate,
            DeathOrDepositDate = c.DeathOrDepositDate,
            IsDeposit = c.IsDeposit,
            DispositionDeadline = c.DispositionDeadline,
            Circumstance = c.Circumstance,
            DescriptiveSigns = c.DescriptiveSigns,
            CompanionPresent = c.CompanionPresent,
            DepositingAuthority = c.DepositingAuthority,
            OriginService = c.OriginService,
            InformationSource = c.InformationSource,
            InternalNotes = c.InternalNotes,
        },
        c.AdjustedTitle,
        c.AdjustedBody,
        c.AdjustedFrom,
        c.PublicCode,
        c.Stage,
        c.CaseType.ClosureReasons,
        c.CreatedAt,
        c.CreatedBy,
        c.UpdatedAt,
        c.Version);

    public static IQueryable<Case> Search(this IQueryable<Case> query, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return query;
        }

        var pattern = SearchPattern.Contains(text);
        return query.Where(c =>
            EF.Functions.ILike(c.Reference, pattern, SearchPattern.Escape)
            || EF.Functions.ILike(c.FullName!, pattern, SearchPattern.Escape)
            || EF.Functions.ILike(c.Nickname!, pattern, SearchPattern.Escape));
    }

    public static IQueryable<Case> InStatus(this IQueryable<Case> query, ReleaseStatus? status)
        => status is null ? query : query.Where(c => c.Stage == CaseStage.Active).WithRelease(status.Value);

    /// <summary>Sans état choisi, un dossier clôturé ne se retrouve qu'en cherchant un texte.</summary>
    public static IQueryable<Case> InStage(this IQueryable<Case> query, CaseStage? stage, string? text) => stage is not null
        ? query.Where(c => c.Stage == stage)
        : string.IsNullOrWhiteSpace(text) ? query.Where(c => c.Stage != CaseStage.Closed) : query;

    private static IQueryable<Case> WithRelease(this IQueryable<Case> query, ReleaseStatus status) => status switch
    {
        ReleaseStatus.Draft => query.Where(c => !c.Releases.Any(v =>
            v.Status == ReleaseStatus.Published || (v.Number == c.VersionCount && v.Status != ReleaseStatus.Recalled))),

        // Un avis reste en ligne pendant que la version suivante se prépare.
        ReleaseStatus.Published => query.Where(c => c.Releases.Any(v => v.Status == ReleaseStatus.Published)),
        _ => query.Where(c => c.Releases.Any(v => v.Number == c.VersionCount && v.Status == status)),
    };

    /// <summary>Un envoi a échoué, ou l'avis n'est plus en cours mais circule encore. Mêmes règles que <see cref="PublicationExtensions"/>.</summary>
    public static IQueryable<Case> WithChannelsToCheck(this IQueryable<Case> query) => query.Where(c => c.Publications.Any(p =>
        (p.State == DeliveryState.Failed
            && p.RemovalState == null
            && p.Release.Status == ReleaseStatus.Published
            && c.Stage == CaseStage.Active)
        || (p.State == DeliveryState.Done
            && (p.RemovalState == null || p.RemovalState == DeliveryState.Failed)
            && (p.Release.Status != ReleaseStatus.Published || c.Stage != CaseStage.Active))));

    /// <summary>En ligne, sans retour ni action depuis cette date. Toute modification d'une de ces lignes compte.</summary>
    public static IQueryable<Case> QuietSince(this IQueryable<Case> query, DateTimeOffset date) => query.Where(c =>
        c.Stage == CaseStage.Active
        && c.UpdatedAt <= date
        && c.Releases.Any(v => v.Status == ReleaseStatus.Published)
        && c.Releases.All(v => v.UpdatedAt <= date)
        && c.Feedbacks.All(f => f.UpdatedAt <= date)
        && c.Publications.All(p => p.UpdatedAt <= date));

    /// <summary>Dossiers dont l'avis en attente a été envoyé par une autre personne.</summary>
    public static IQueryable<Case> SentByOthers(this IQueryable<Case> query, Guid userId)
        => query.Where(c => c.Releases.Any(v => v.Number == c.VersionCount && v.CreatedBy != userId));

    /// <summary>Le plus ancien d'abord : une famille attend peut-être cet avis.</summary>
    public static IQueryable<Case> OldestFirst(this IQueryable<Case> query) => query.OrderBy(c => c.UpdatedAt).ThenBy(c => c.Id);

    /// <summary>Ce qui attend une décision se traite dans l'ordre d'arrivée ; le reste se lit du plus récent au plus ancien.</summary>
    public static IQueryable<Case> InWorkOrder(this IQueryable<Case> query, ReleaseStatus? status)
        => status == ReleaseStatus.PendingApproval ? query.OldestFirst() : query.LatestFirst();

    public static IQueryable<Case> LatestFirst(this IQueryable<Case> query) => query.OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id);
}
