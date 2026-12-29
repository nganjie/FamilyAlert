using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Extensions;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class EstablishmentReviewService(
    IRepository repository,
    IEstablishmentScope scope,
    IAccountService accounts,
    IAccountTokenService tokens,
    IEmailSender email,
    TimeProvider clock)
    : BaseRepository(repository), IEstablishmentReviewService
{
    public async Task<ApiResponse<PaginatedResponse<EstablishmentListItemDto>>> SearchAsync(EstablishmentFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var page = await Repository.Query<Establishment>()
            .Where(e => filter.Status == null || e.Status == filter.Status)
            .Search(filter.Q)
            .ToReviewFirst()
            .Select(EstablishmentExtensions.ToListItem)
            .PaginateAsync(filter, ct);
        return ApiResponse<PaginatedResponse<EstablishmentListItemDto>>.Ok(page);
    }

    public async Task<ApiResponse<EstablishmentDetailDto>> GetAsync(Guid id, CancellationToken ct)
        => await Repository.Query<Establishment>().Where(e => e.Id == id).Select(EstablishmentExtensions.ToDetail).SingleOrDefaultAsync(ct)
            is { } detail
            ? ApiResponse<EstablishmentDetailDto>.Ok(detail)
            : ApiResponse<EstablishmentDetailDto>.Fail(EstablishmentErrorCodes.NotFound);

    public async Task<ApiResponse<ActivationDto>> ApproveAsync(Guid id, CancellationToken ct)
    {
        var establishment = await FindAsync(id, ct);
        if (Refusal(establishment, EstablishmentStatus.Pending) is { } code)
        {
            return ApiResponse<ActivationDto>.Fail(code);
        }

        return await ActivateAsync(establishment!, ct);
    }

    public async Task<ApiResponse<CreatedEstablishmentDto>> CreateAsync(EstablishmentRequest request, CancellationToken ct)
    {
        var establishment = EstablishmentRegistrationService.ToEstablishment(request);
        Repository.Add(establishment);
        var activation = await ActivateAsync(establishment, ct);
        return activation.Success
            ? ApiResponse<CreatedEstablishmentDto>.Ok(new CreatedEstablishmentDto(establishment.Id, activation.Data!))
            : ApiResponse<CreatedEstablishmentDto>.Fail(activation.ErrorCode!);
    }

    public async Task<ApiResponse<EmailOutcomeDto>> RejectAsync(Guid id, string reason, CancellationToken ct)
    {
        var establishment = await FindAsync(id, ct);
        if (Refusal(establishment, EstablishmentStatus.Pending) is { } code)
        {
            return ApiResponse<EmailOutcomeDto>.Fail(code);
        }

        var message = EmailTemplates.RequestRejected(establishment!.ApplicantEmail!, establishment.Name, reason.Trim());
        Decide(establishment, EstablishmentStatus.Rejected, reason);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<EmailOutcomeDto>.Ok(new EmailOutcomeDto(await email.SendAsync(message, ct)))
            : ApiResponse<EmailOutcomeDto>.Fail(EstablishmentErrorCodes.AlreadyDecided);
    }

    public Task<ApiResponse> SuspendAsync(Guid id, string reason, CancellationToken ct)
        => ChangeStatusAsync(id, EstablishmentStatus.Active, EstablishmentStatus.Suspended, reason, ct);

    public Task<ApiResponse> ReactivateAsync(Guid id, CancellationToken ct)
        => ChangeStatusAsync(id, EstablishmentStatus.Suspended, EstablishmentStatus.Active, reason: null, ct);

    public async Task<ApiResponse> UpdateIdentityAsync(Guid id, UpdateEstablishmentIdentityRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await FindAsync(id, ct) is not { } establishment)
        {
            return ApiResponse.Fail(EstablishmentErrorCodes.NotFound);
        }

        Repository.ExpectVersion(establishment, request.Version);
        establishment.Name = request.Name.Trim();
        establishment.Type = request.Type;
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    private static string? Refusal(Establishment? establishment, EstablishmentStatus expected)
    {
        if (establishment is null)
        {
            return EstablishmentErrorCodes.NotFound;
        }

        return establishment.Status == expected ? null : EstablishmentErrorCodes.AlreadyDecided;
    }

    private Task<Establishment?> FindAsync(Guid id, CancellationToken ct)
        => Repository.Track<Establishment>().SingleOrDefaultAsync(e => e.Id == id, ct);

    private async Task<ApiResponse> ChangeStatusAsync(
        Guid id, EstablishmentStatus from, EstablishmentStatus to, string? reason, CancellationToken ct)
    {
        var establishment = await FindAsync(id, ct);
        if (Refusal(establishment, from) is { } code)
        {
            return ApiResponse.Fail(code);
        }

        Decide(establishment!, to, reason);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? ApiResponse.Ok() : ApiResponse.Fail(EstablishmentErrorCodes.AlreadyDecided);
    }

    /// <summary>Rend l'établissement actif, avec ses rôles, ses types de cas et son premier administrateur, en un seul enregistrement.</summary>
    private async Task<ApiResponse<ActivationDto>> ActivateAsync(Establishment establishment, CancellationToken ct)
    {
        var address = establishment.ApplicantEmail!;
        if (await accounts.IsEmailTakenAsync(address, ct))
        {
            return ApiResponse<ActivationDto>.Fail(AccountErrorCodes.EmailUnavailable);
        }

        var (outcome, accountId, link) = await scope.RunAsync(establishment.Id, async () =>
        {
            var account = accounts.Create(address, AccountKind.User, establishment.Id);
            var administration = DefaultRoles.Administration();
            Repository.Add(new User(account.Id) { Name = establishment.ApplicantName!, Phone = establishment.ApplicantPhone! });
            Repository.Add(administration);
            Repository.AddRange(DefaultRoles.Others());
            Repository.AddRange(DefaultCaseTypes.All(establishment.Type));
            Repository.Add(new UserRole { UserId = account.Id, RoleId = administration.Id });
            Decide(establishment, EstablishmentStatus.Active, reason: null);
            var activationLink = await tokens.IssueLinkAsync(account.Id, AccountTokenPurpose.Activation, ct);
            return (await Repository.SaveAsync(ct), account.Id, activationLink);
        });

        return outcome switch
        {
            SaveOutcome.Saved => ApiResponse<ActivationDto>.Ok(new ActivationDto(
                accountId, link, await email.SendAsync(EmailTemplates.Activation(address, link), ct))),
            SaveOutcome.UniqueViolation => ApiResponse<ActivationDto>.Fail(AccountErrorCodes.EmailUnavailable),
            _ => ApiResponse<ActivationDto>.Fail(EstablishmentErrorCodes.AlreadyDecided),
        };
    }

    /// <summary>Le jeton de version protège la décision : de deux décisions simultanées, seule la première est enregistrée.</summary>
    private void Decide(Establishment establishment, EstablishmentStatus status, string? reason)
    {
        establishment.Status = status;
        establishment.DecisionReason = reason?.Trim();
        establishment.DecidedAt = clock.GetUtcNow();
        establishment.ApplicantName = null;
        establishment.ApplicantPhone = null;
        establishment.ApplicantEmail = null;
    }
}
