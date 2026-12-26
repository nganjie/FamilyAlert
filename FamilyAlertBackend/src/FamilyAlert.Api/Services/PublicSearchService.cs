using System.Globalization;
using System.Security.Cryptography;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class PublicSearchService(
    IRepository repository, ISearchTokenService tokens, ISmsSender sms, NotificationSignal signal, TimeProvider clock)
    : BaseRepository(repository), IPublicSearchService
{
    private const string CodeLetters = "abcdefghjkmnpqrstuvwxyz23456789";
    private const int CodeLength = 20;
    private const int MaxTries = 3;

    public ApiResponse<SearchAvailabilityDto> GetAvailability()
        => ApiResponse<SearchAvailabilityDto>.Ok(new SearchAvailabilityDto(sms.IsAvailable));

    public async Task<ApiResponse<SearchChallengeDto>> SubmitAsync(SubmitSearchRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Un robot reçoit la même réponse qu'une personne.
        if (!string.IsNullOrEmpty(request.Website))
        {
            return ApiResponse<SearchChallengeDto>.Ok(new SearchChallengeDto(Guid.CreateVersion7()));
        }

        if (!sms.IsAvailable)
        {
            return ApiResponse<SearchChallengeDto>.Fail(SearchErrorCodes.NotAvailable);
        }

        var person = Clean(request.Person);
        var refusal = !request.Consent ? SearchErrorCodes.ConsentRequired : Check(person);
        if (refusal is null && Text.TrimToNull(request.Name) is null)
        {
            refusal = CommonErrorCodes.InvalidRequest;
        }

        if (refusal is not null)
        {
            return ApiResponse<SearchChallengeDto>.Fail(refusal);
        }

        var search = new SearchRequest
        {
            TrackingCode = RandomNumberGenerator.GetString(CodeLetters, CodeLength),
            RequesterName = Text.TrimToNull(request.Name),
            RequesterPhone = PhoneNumbers.Normalize(request.Phone),
            Relationship = request.Relationship,
            ConsentedAt = clock.GetUtcNow(),
        };
        Fill(search, person);
        Repository.Add(search);
        var sent = await SendCodeAsync(search, ct);
        return sent.Success
            ? ApiResponse<SearchChallengeDto>.Ok(new SearchChallengeDto(search.Id))
            : ApiResponse<SearchChallengeDto>.Fail(sent.ErrorCode!);
    }

    public async Task<ApiResponse> ResendCodeAsync(Guid id, CancellationToken ct)
        => await Repository.Query<SearchRequest>().SingleOrDefaultAsync(s => s.Id == id && s.Status == SearchStatus.Unconfirmed, ct) is { } search
            ? await SendCodeAsync(search, ct)
            : ApiResponse.Fail(SearchErrorCodes.NotFound);

    public async Task<ApiResponse<SearchSessionDto>> ConfirmAsync(Guid id, string code, CancellationToken ct)
    {
        if (!await Repository.Query<SearchRequest>().AnyAsync(s => s.Id == id && s.Status == SearchStatus.Unconfirmed, ct)
            || !await tokens.VerifyCodeAsync(id, code, ct))
        {
            return FailSession(SearchErrorCodes.CodeInvalid);
        }

        // Deux confirmations simultanées peuvent viser le même numéro : la seconde recommence.
        for (var attempt = 0; attempt < MaxTries; attempt++)
        {
            if (await TryActivateAsync(id, ct) is { } response)
            {
                return response;
            }
        }

        return FailSession(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse> SendTrackingCodeAsync(string trackingCode, CancellationToken ct)
        => await FindTrackedAsync(trackingCode, ct) is { } search
            ? await SendCodeAsync(search, ct)
            : ApiResponse.Fail(SearchErrorCodes.NotFound);

    public async Task<ApiResponse<SearchSessionDto>> OpenSessionAsync(string trackingCode, string code, CancellationToken ct)
    {
        if (await FindTrackedAsync(trackingCode, ct) is not { } search || !await tokens.VerifyCodeAsync(search.Id, code, ct))
        {
            return FailSession(SearchErrorCodes.CodeInvalid);
        }

        var session = tokens.OpenSession(search.Id);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<SearchSessionDto>.Ok(new SearchSessionDto(session, search.TrackingCode, search.Reference!))
            : FailSession(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<MySearchDto>> GetMineAsync(string? session, CancellationToken ct)
        => await tokens.FindSessionAsync(session, ct) is { } id && await ReadAsync(id, ct) is { } mine
            ? ApiResponse<MySearchDto>.Ok(mine)
            : FailMine(SearchErrorCodes.SessionExpired);

    public Task<ApiResponse<MySearchDto>> UpdateMineAsync(string? session, UpdateSearchRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var person = Clean(request.Person);
        return Check(person) is { } refusal
            ? Task.FromResult(FailMine(refusal))
            : ChangeAsync(
                session,
                search =>
                {
                    if (search.Status != SearchStatus.Active)
                    {
                        return false;
                    }

                    Fill(search, person);
                    if (Repository.HasChanges(search))
                    {
                        Repository.ExpectVersion(search, request.Version);
                        search.NeedsAnalysis = true;
                    }

                    return true;
                },
                ct);
    }

    public Task<ApiResponse<MySearchDto>> ResolveMineAsync(string? session, CancellationToken ct) => EndAsync(session, SearchStatus.Resolved, ct);

    public Task<ApiResponse<MySearchDto>> WithdrawMineAsync(string? session, CancellationToken ct) => EndAsync(session, SearchStatus.Withdrawn, ct);

    public Task<ApiResponse<MySearchDto>> ReactivateMineAsync(string? session, CancellationToken ct) => ChangeAsync(
        session,
        search =>
        {
            if (search.Status != SearchStatus.Exhausted || search.WasReactivated)
            {
                return false;
            }

            search.WasReactivated = true;
            Activate(search);
            return true;
        },
        ct);

    private static ApiResponse<SearchSessionDto> FailSession(string code) => ApiResponse<SearchSessionDto>.Fail(code);

    private static ApiResponse<MySearchDto> FailMine(string code) => ApiResponse<MySearchDto>.Fail(code);

    private static SearchedPersonDto Clean(SearchedPersonDto person) => person with
    {
        FullName = Text.TrimToNull(person.FullName),
        Nickname = Text.TrimToNull(person.Nickname),
        Origin = Text.TrimToNull(person.Origin),
        LastCity = Text.TrimToNull(person.LastCity),
        DescriptiveSigns = Text.TrimToNull(person.DescriptiveSigns),
    };

    private static void Fill(SearchRequest search, SearchedPersonDto person)
    {
        search.Situation = person.Situation;
        search.FullName = person.FullName;
        search.Nickname = person.Nickname;
        search.Sex = person.Sex;
        search.Age = person.Age;
        search.Origin = person.Origin;
        search.LastNewsDate = person.LastNewsDate;
        search.LastCity = person.LastCity;
        search.LastRegion = person.LastRegion;
        search.DescriptiveSigns = person.DescriptiveSigns;
    }

    private string? Check(SearchedPersonDto person)
    {
        if (person.LastNewsDate > CameroonTime.Today(clock))
        {
            return CommonErrorCodes.InvalidRequest;
        }

        return MatchScorer.IsComparable(person) ? null : SearchErrorCodes.TooVague;
    }

    /// <summary>Le SMS part après l'enregistrement : un code reçu est toujours un code connu.</summary>
    private async Task<ApiResponse> SendCodeAsync(SearchRequest search, CancellationToken ct)
    {
        if (!sms.IsAvailable)
        {
            return ApiResponse.Fail(SearchErrorCodes.NotAvailable);
        }

        if (await tokens.IssueCodeAsync(search, ct) is not { } code)
        {
            return ApiResponse.Fail(SearchErrorCodes.TooManyCodes);
        }

        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
        }

        return await sms.SendAsync(search.RequesterPhone!, SmsTexts.Code(code), ct)
            ? ApiResponse.Ok()
            : ApiResponse.Fail(SearchErrorCodes.CodeNotSent);
    }

    private Task<SearchRequest?> FindTrackedAsync(string trackingCode, CancellationToken ct)
        => Repository.Query<SearchRequest>().SingleOrDefaultAsync(
            s => s.TrackingCode == trackingCode && s.Status != SearchStatus.Unconfirmed && s.ErasedAt == null, ct);

    /// <summary>Rien si une autre confirmation est passée avant : il faut recommencer.</summary>
    private async Task<ApiResponse<SearchSessionDto>?> TryActivateAsync(Guid id, CancellationToken ct)
    {
        if (await Repository.Track<SearchRequest>().SingleOrDefaultAsync(s => s.Id == id, ct) is not { Status: SearchStatus.Unconfirmed } search)
        {
            return FailSession(SearchErrorCodes.CodeInvalid);
        }

        var active = await Repository.Query<SearchRequest>()
            .Where(s => s.RequesterPhone == search.RequesterPhone && s.Status == SearchStatus.Active)
            .OrderByDescending(s => s.ActivatedAt)
            .Select(s => new { s.Id, IsReported = s.Reports.Any(r => r.Kind == SearchReportKind.TooManyRequests && r.HandledAt == null) })
            .ToListAsync(ct);
        if (active.Count >= SearchLimits.MaxActivePerPhone)
        {
            Repository.Remove(search);
            if (!active.Exists(s => s.IsReported))
            {
                Repository.Add(new SearchReport { SearchRequestId = active[0].Id, Kind = SearchReportKind.TooManyRequests });
            }

            return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? FailSession(SearchErrorCodes.TooMany) : null;
        }

        var year = CameroonTime.Today(clock).Year;
        if (await Repository.Track<SearchCounter>().SingleOrDefaultAsync(c => c.Year == year, ct) is not { } counter)
        {
            counter = new SearchCounter { Year = year };
            Repository.Add(counter);
        }

        var reference = string.Create(CultureInfo.InvariantCulture, $"DR-{year}-{++counter.LastNumber:D4}");
        search.Reference = reference;
        Activate(search);
        Repository.Add(new SearchMessage
        {
            SearchRequestId = id,
            Subject = SearchMessageSubject.Confirmed,
            NextAttemptAt = clock.GetUtcNow(),
        });
        var session = tokens.OpenSession(id);
        var trackingCode = search.TrackingCode;
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return null;
        }

        signal.Raise();
        return ApiResponse<SearchSessionDto>.Ok(new SearchSessionDto(session, trackingCode, reference));
    }

    private void Activate(SearchRequest search)
    {
        var now = clock.GetUtcNow();
        search.Status = SearchStatus.Active;
        search.ActivatedAt = now;
        search.NextAnalysisAt = now;
        search.Attempts = 0;
        search.EndedAt = null;
    }

    private Task<ApiResponse<MySearchDto>> EndAsync(string? session, SearchStatus status, CancellationToken ct) => ChangeAsync(
        session,
        search =>
        {
            if (search.Status == status)
            {
                return true;
            }

            if (search.Status is not (SearchStatus.Active or SearchStatus.Exhausted))
            {
                return false;
            }

            search.Status = status;
            search.NextAnalysisAt = null;
            search.EndedAt = clock.GetUtcNow();
            return true;
        },
        ct);

    /// <param name="change">Faux si l'état de la demande ne le permet plus.</param>
    private async Task<ApiResponse<MySearchDto>> ChangeAsync(string? session, Func<SearchRequest, bool> change, CancellationToken ct)
    {
        if (await tokens.FindSessionAsync(session, ct) is not { } id)
        {
            return FailMine(SearchErrorCodes.SessionExpired);
        }

        if (!change(await Repository.Track<SearchRequest>().SingleAsync(s => s.Id == id, ct)))
        {
            return FailMine(SearchErrorCodes.Closed);
        }

        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return FailMine(CommonErrorCodes.ConcurrentUpdate);
        }

        signal.Raise();
        return ApiResponse<MySearchDto>.Ok((await ReadAsync(id, ct))!);
    }

    private async Task<MySearchDto?> ReadAsync(Guid id, CancellationToken ct)
    {
        var state = await Repository.Query<SearchRequest>()
            .Where(s => s.Id == id && s.ErasedAt == null)
            .Select(s => new { s.Reference, s.Status, s.NextAnalysisAt, s.WasReactivated, s.CreatedAt, s.Version })
            .SingleOrDefaultAsync(ct);
        return state is null
            ? null
            : new MySearchDto(
                state.Reference!,
                state.Status,
                state.Status == SearchStatus.Active ? state.NextAnalysisAt : null,
                state.Status == SearchStatus.Exhausted && !state.WasReactivated,
                await Repository.Query<SearchRequest>().Where(s => s.Id == id).Select(SearchExtensions.ToPerson).SingleAsync(ct),
                state.CreatedAt,
                state.Version);
    }
}
