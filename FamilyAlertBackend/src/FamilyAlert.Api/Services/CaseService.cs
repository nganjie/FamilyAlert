using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class CaseService(
    IRepository repository,
    ICurrentUserService currentUser,
    IFeedbackService feedbacks, IMatchService matches,
    INotificationService notifications,
    TimeProvider clock)
    : BaseRepository(repository), ICaseService
{
    /// <summary>Essais pour obtenir un numéro quand plusieurs dossiers s'ouvrent au même instant.</summary>
    private const int MaxNumberAttempts = 10;
    private const int ToDoCount = 5;

    public async Task<ApiResponse<PaginatedResponse<CaseListItemDto>>> SearchAsync(CaseFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var page = await Repository.Query<Case>()
            .Search(filter.Q)
            .InStage(filter.Stage, filter.Q)
            .InStatus(filter.Status)
            .InWorkOrder(filter.Status)
            .Select(CaseExtensions.ToListItem)
            .PaginateAsync(filter, ct);
        return ApiResponse<PaginatedResponse<CaseListItemDto>>.Ok(page);
    }

    public async Task<ApiResponse<ToDoDto>> GetToDoAsync(CancellationToken ct)
    {
        var settings = await Repository.Query<Establishment>()
            .Where(e => e.Id == currentUser.EstablishmentId)
            .Select(e => new { e.AllowsSelfApproval, e.QuietDays })
            .SingleAsync(ct);
        var toApprove = Repository.Query<Case>().InStatus(ReleaseStatus.PendingApproval);
        if (!settings.AllowsSelfApproval)
        {
            toApprove = toApprove.SentByOthers(currentUser.AccountId);
        }

        return ApiResponse<ToDoDto>.Ok(new ToDoDto(
            await ListToDoAsync(Permission.ApproveReleases, toApprove, ct),
            await ListToDoAsync(Permission.EditCases, Repository.Query<Case>().InStatus(ReleaseStatus.NeedsCorrection), ct),
            await ListToDoAsync(Permission.PublishReleases, Repository.Query<Case>().InStatus(ReleaseStatus.Approved), ct),
            await ListToDoAsync(Permission.PublishReleases, Repository.Query<Case>().WithChannelsToCheck(), ct),
            await ListToDoAsync(
                Permission.CloseCases, Repository.Query<Case>().QuietSince(clock.GetUtcNow().AddDays(-settings.QuietDays)), ct),
            await feedbacks.ListToDoAsync(ToDoCount, ct),
            await matches.ListToDoAsync(ToDoCount, ct)));
    }

    public async Task<ApiResponse<IReadOnlyList<CaseSheetTypeDto>>> ListTypesAsync(CancellationToken ct)
    {
        var types = await Repository.Query<CaseType>()
            .Where(t => t.IsActive)
            .OrderBy(t => t.NormalizedName)
            .Select(t => new CaseSheetTypeDto(t.Id, t.Name, t.Family, t.Fields, t.RequiredFields))
            .ToListAsync(ct);
        return ApiResponse<IReadOnlyList<CaseSheetTypeDto>>.Ok(types);
    }

    public async Task<ApiResponse<CaseDetailDto>> GetAsync(Guid id, CancellationToken ct)
        => await ReadAsync(id, ct) is { } detail ? ApiResponse<CaseDetailDto>.Ok(detail) : Fail(CaseErrorCodes.NotFound);

    public async Task<ApiResponse<CaseDetailDto>> CreateAsync(SaveCaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Id is { } known && await ReadAsync(known, ct) is { } existing)
        {
            return ApiResponse<CaseDetailDto>.Ok(existing);
        }

        if (await FindTypeAsync(request.CaseTypeId, ct) is not { IsActive: true } type)
        {
            return Fail(CaseTypeErrorCodes.NotFound);
        }

        var establishment = await Repository.Query<Establishment>()
            .Where(e => e.Id == currentUser.EstablishmentId)
            .Select(e => e.Name)
            .SingleAsync(ct);
        var year = CameroonTime.Today(clock).Year;
        for (var attempt = 0; attempt < MaxNumberAttempts; attempt++)
        {
            var created = new Case
            {
                Id = request.Id is { } id && id != Guid.Empty ? id : Guid.CreateVersion7(),
                Reference = CaseReference.Create(establishment, year, await TakeNumberAsync(year, ct)),
                CaseTypeId = type.Id,
            };
            Apply(request, type, created);
            Repository.Add(created);
            if (await Repository.SaveAsync(ct) == SaveOutcome.Saved)
            {
                return await GetAsync(created.Id, ct);
            }
        }

        return Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<CaseDetailDto>> SaveAsync(Guid id, SaveCaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await Repository.Track<Case>().SingleOrDefaultAsync(c => c.Id == id, ct) is not { } edited)
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        if (edited.Stage != CaseStage.Active)
        {
            return Fail(CaseErrorCodes.NotActive);
        }

        if (await IsLockedAsync(edited, ct))
        {
            return Fail(CaseErrorCodes.Locked);
        }

        var isSameType = edited.CaseTypeId == request.CaseTypeId;
        if (!isSameType && edited.VersionCount > 0)
        {
            return Fail(CaseErrorCodes.TypeLocked);
        }

        if (await FindTypeAsync(request.CaseTypeId, ct) is not { } type || !(isSameType || type.IsActive))
        {
            return Fail(CaseTypeErrorCodes.NotFound);
        }

        edited.CaseTypeId = type.Id;
        Apply(request, type, edited);

        // Demande renvoyée après une réponse perdue : elle a déjà abouti, ce n'est pas un conflit.
        if (!Repository.HasChanges(edited))
        {
            return await GetAsync(id, ct);
        }

        Repository.ExpectVersion(edited, request.Version);
        return await FinishAsync(id, ct);
    }

    public async Task<ApiResponse<CaseDetailDto>> SubmitAsync(Guid id, SubmitCaseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await ReadAsync(id, ct) is not { } detail)
        {
            return Fail(CaseErrorCodes.NotFound);
        }

        if (detail.Stage != CaseStage.Active)
        {
            return Fail(CaseErrorCodes.NotActive);
        }

        if (detail.Status is ReleaseStatus.PendingApproval or ReleaseStatus.Approved)
        {
            return Fail(CaseErrorCodes.Locked);
        }

        // Le contenu lu ci-dessus est bien celui que la personne voit : sinon l'enregistrement échouera aussi.
        if (detail.Version != request.Version)
        {
            return Fail(CommonErrorCodes.ConcurrentUpdate);
        }

        if (detail.Problems.Count > 0)
        {
            return Fail(CaseErrorCodes.NotReady);
        }

        if (detail.IsUnchanged)
        {
            return Fail(CaseErrorCodes.Unchanged);
        }

        var submitted = await Repository.Track<Case>().SingleAsync(c => c.Id == id, ct);
        Repository.ExpectVersion(submitted, request.Version);
        submitted.VersionCount++;
        var release = new ReleaseVersion
        {
            CaseId = id,
            Number = submitted.VersionCount,
            Content = detail.Preview,
            Fingerprint = CaseReview.Fingerprint(detail.Preview),
            IsTextAdjusted = detail.IsTextAdjusted,
        };
        Repository.Add(release);
        await notifications.PrepareSubmittedAsync(release, ct);
        var reply = await FinishAsync(id, ct);
        notifications.SendSoon();
        return reply;
    }

    public async Task<ApiResponse<CaseDetailDto>> RecallAsync(Guid id, CancellationToken ct)
    {
        var stage = await Repository.Query<Case>().Where(c => c.Id == id).Select(c => (CaseStage?)c.Stage).SingleOrDefaultAsync(ct);
        if (stage != CaseStage.Active)
        {
            return Fail(stage is null ? CaseErrorCodes.NotFound : CaseErrorCodes.NotActive);
        }

        if (await Repository.Track<ReleaseVersion>()
                .SingleOrDefaultAsync(
                    v => v.CaseId == id && (v.Status == ReleaseStatus.PendingApproval || v.Status == ReleaseStatus.Approved), ct) is not { } current)
        {
            return Fail(CaseErrorCodes.NotPending);
        }

        current.Status = ReleaseStatus.Recalled;
        return await FinishAsync(id, ct);
    }

    private static ApiResponse<CaseDetailDto> Fail(string code) => ApiResponse<CaseDetailDto>.Fail(code);

    private static string? Clean(string? text)
        => text?.Replace("\0", string.Empty, StringComparison.Ordinal).Trim() is { Length: > 0 } clean ? clean : null;

    /// <summary>N'écrit que les informations du type : les autres restent, au cas où l'on y reviendrait.</summary>
    private static void Write(PersonInfoDto person, IReadOnlyCollection<DictionaryField> fields, Case target)
    {
        foreach (var field in fields)
        {
            switch (field)
            {
                case DictionaryField.FullName:
                    target.FullName = Clean(person.FullName);
                    break;
                case DictionaryField.Nickname:
                    target.Nickname = Clean(person.Nickname);
                    break;
                case DictionaryField.Sex:
                    target.Sex = person.Sex;
                    break;
                case DictionaryField.Age:
                    target.AgeFrom = person.AgeFrom;
                    target.AgeTo = person.AgeFrom is null ? null : person.AgeTo;
                    target.IsAgeEstimated = person.IsAgeEstimated;
                    break;
                case DictionaryField.BirthDate:
                    target.BirthDate = person.BirthDate;
                    break;
                case DictionaryField.Origin:
                    target.Origin = Clean(person.Origin);
                    break;
                case DictionaryField.AdmissionDate:
                    target.AdmissionDate = person.AdmissionDate;
                    break;
                case DictionaryField.CareEndDate:
                    target.CareEndDate = person.CareEndDate;
                    break;
                case DictionaryField.DeathOrDepositDate:
                    target.DeathOrDepositDate = person.DeathOrDepositDate;
                    target.IsDeposit = person.IsDeposit;
                    break;
                case DictionaryField.DispositionDeadline:
                    target.DispositionDeadline = person.DispositionDeadline;
                    break;
                case DictionaryField.Circumstance:
                    target.Circumstance = person.Circumstance;
                    break;
                case DictionaryField.DescriptiveSigns:
                    target.DescriptiveSigns = Clean(person.DescriptiveSigns);
                    break;
                case DictionaryField.CompanionPresent:
                    target.CompanionPresent = person.CompanionPresent;
                    break;
                case DictionaryField.DepositingAuthority:
                    target.DepositingAuthority = Clean(person.DepositingAuthority);
                    break;
                case DictionaryField.OriginService:
                    target.OriginService = Clean(person.OriginService);
                    break;
                case DictionaryField.InformationSource:
                    target.InformationSource = person.InformationSource;
                    break;
                case DictionaryField.InternalNotes:
                    target.InternalNotes = Clean(person.InternalNotes);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(fields), field, "Champ absent de la fiche.");
            }
        }
    }

    private static void Apply(SaveCaseRequest request, CaseType type, Case target)
    {
        Write(request.Person, type.Fields, target);
        var title = Clean(request.Text?.Title);
        var body = Clean(request.Text?.Body.ReplaceLineEndings("\n"));
        if (title is null || body is null)
        {
            (target.AdjustedTitle, target.AdjustedBody, target.AdjustedFrom) = (null, null, null);
        }
        else if (title != target.AdjustedTitle || body != target.AdjustedBody)
        {
            var person = PersonValues.From(request.Person, type.Family).Only(type.Fields);
            (target.AdjustedTitle, target.AdjustedBody) = (title, body);
            target.AdjustedFrom = CaseReview.Fingerprint(Compose(type.Title, type.Body, person));
        }
    }

    private static AdjustedText Compose(string title, string body, PersonValues person)
        => new(ReleaseComposer.ComposeDraft(title, person), ReleaseComposer.ComposeDraft(body, person));

    private Task<CaseType?> FindTypeAsync(Guid id, CancellationToken ct)
        => Repository.Query<CaseType>().SingleOrDefaultAsync(t => t.Id == id, ct);

    private Task<bool> IsLockedAsync(Case edited, CancellationToken ct)
        => Repository.Query<ReleaseVersion>()
            .AnyAsync(
                v => v.CaseId == edited.Id
                    && v.Number == edited.VersionCount
                    && (v.Status == ReleaseStatus.PendingApproval || v.Status == ReleaseStatus.Approved),
                ct);

    private async Task<ToDoListDto> ListToDoAsync(Permission permission, IQueryable<Case> cases, CancellationToken ct)
    {
        if (!currentUser.Has(permission))
        {
            return new ToDoListDto(0, []);
        }

        var page = await cases.OldestFirst().Select(CaseExtensions.ToListItem).PaginateAsync(new PageRequest(0, ToDoCount), ct);
        return new ToDoListDto(page.Meta.Total, page.Data);
    }

    /// <summary>Prépare le numéro suivant ; il n'est pris qu'à l'enregistrement du dossier.</summary>
    private async Task<int> TakeNumberAsync(int year, CancellationToken ct)
    {
        if (await Repository.Track<CaseCounter>().SingleOrDefaultAsync(c => c.Year == year, ct) is not { } counter)
        {
            counter = new CaseCounter { Year = year };
            Repository.Add(counter);
        }

        return ++counter.LastNumber;
    }

    private async Task<ApiResponse<CaseDetailDto>> FinishAsync(Guid id, CancellationToken ct)
        => await Repository.SaveAsync(ct) == SaveOutcome.Saved ? await GetAsync(id, ct) : Fail(CommonErrorCodes.ConcurrentUpdate);

    private async Task<CaseDetailDto?> ReadAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Query<Case>().Where(c => c.Id == id).Select(CaseExtensions.ToSheet).SingleOrDefaultAsync(ct) is not { } sheet)
        {
            return null;
        }

        var releases = await Repository.Query<ReleaseVersion>().Where(v => v.CaseId == id).OrderByDescending(v => v.Number).ToListAsync(ct);
        var establishment = await Repository.Query<Establishment>()
            .Where(e => e.Id == currentUser.EstablishmentId)
            .Select(e => new { e.Name, e.City, e.Phone, e.AllowsSelfApproval })
            .SingleAsync(ct);
        var events = await Repository.Query<CaseEvent>().Where(e => e.CaseId == id).OrderByDescending(e => e.CreatedAt).ToListAsync(ct);
        var authorIds = releases.SelectMany(v => new[] { v.CreatedBy, v.UpdatedBy, v.DecidedBy, v.PublishedBy, v.WithdrawnBy })
            .Concat(events.Select(e => e.CreatedBy))
            .Append(sheet.CreatedBy).Distinct().ToList();
        var authors = await Repository.Query<User>().Where(u => authorIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name, ct);

        var automatic = Compose(sheet.TitleTemplate, sheet.BodyTemplate, PersonValues.From(sheet.Person, sheet.Type.Family).Only(sheet.Type.Fields));
        var adjusted = sheet.AdjustedTitle is null ? null : new AdjustedText(sheet.AdjustedTitle, sheet.AdjustedBody!);
        var text = adjusted ?? automatic;
        var latest = releases.FirstOrDefault();
        var online = releases.Find(v => v.Status == ReleaseStatus.Published);
        var preview = new ReleaseContent(text.Title, text.Body, sheet.Reference, establishment.Name, establishment.City, establishment.Phone);
        var isPending = latest?.Status == ReleaseStatus.PendingApproval;
        var senderId = isPending ? latest!.CreatedBy : currentUser.AccountId;
        var hasApprover = await Repository.Query<User>()
            .AllowedTo(Permission.ApproveReleases)
            .AnyAsync(u => establishment.AllowsSelfApproval || u.Id != senderId, ct);
        var canReadNotes = currentUser.Has(Permission.EditCases) || currentUser.Has(Permission.ApproveReleases);
        return new CaseDetailDto(
            sheet.Id,
            sheet.Reference,
            latest is { Status: not ReleaseStatus.Recalled } ? latest.Status : online?.Status ?? ReleaseStatus.Draft,
            sheet.Type,
            canReadNotes ? sheet.Person : sheet.Person with { InternalNotes = null },
            preview,
            CaseReview.Check(sheet.Type, sheet.Person, adjusted, CameroonTime.Today(clock)),
            adjusted is not null,
            adjusted is not null && sheet.AdjustedFrom != CaseReview.Fingerprint(automatic),
            isPending
                && sheet.Stage == CaseStage.Active
                && currentUser.Has(Permission.ApproveReleases)
                && (establishment.AllowsSelfApproval || senderId != currentUser.AccountId),
            hasApprover,
            sheet.PublicCode,
            online?.Number,
            online is not null && online.Fingerprint == CaseReview.Fingerprint(preview),
            sheet.Stage,
            sheet.ClosureReasons,
            events.ConvertAll(e => new CaseEventDto(
                e.Kind,
                e.CreatedAt,
                NameOf(e.CreatedBy, authors),
                e.ClosureReason,
                canReadNotes || currentUser.Has(Permission.CloseCases) ? e.Comment : null)),
            releases.ConvertAll(v => ToDto(v, authors, canReadNotes, canReadNotes || currentUser.Has(Permission.WithdrawPublications))),
            sheet.CreatedAt,
            NameOf(sheet.CreatedBy, authors),
            sheet.UpdatedAt,
            sheet.Version);
    }

    private static ReleaseVersionDto ToDto(ReleaseVersion version, Dictionary<Guid, string> authors, bool canReadNotes, bool canReadWithdrawal)
    {
        var isEnded = version.Status == ReleaseStatus.Recalled;
        return new ReleaseVersionDto(
            version.Number,
            version.Status,
            version.Content,
            version.Fingerprint,
            version.IsTextAdjusted,
            version.CreatedAt,
            NameOf(version.CreatedBy, authors),
            version.DecidedAt is { } decidedAt
                ? new DecisionDto(
                    decidedAt,
                    NameOf(version.DecidedBy, authors),
                    version.CorrectionReason,
                    canReadNotes ? version.CorrectionComment : null,
                    version.IsSelfApproved)
                : null,
            version.PublishedAt is { } publishedAt
                ? new PublicationDto(
                    publishedAt,
                    NameOf(version.PublishedBy, authors),
                    version.WithdrawnAt,
                    NameOf(version.WithdrawnBy, authors),
                    version.WithdrawalReason,
                    canReadWithdrawal ? version.WithdrawalComment : null)
                : null,
            isEnded ? version.UpdatedAt : null,
            isEnded ? NameOf(version.UpdatedBy, authors) : null);
    }

    private static string? NameOf(Guid? id, Dictionary<Guid, string> authors) => id is { } known ? authors.GetValueOrDefault(known) : null;
}
