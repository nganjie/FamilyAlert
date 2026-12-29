using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class PasswordService(
    IRepository repository,
    ICurrentUserService currentUser,
    IAccountTokenService tokens,
    IAccountService accounts,
    IPasswordPolicy policy,
    IPasswordHasher<Account> hasher,
    IEmailSender email,
    TimeProvider clock)
    : BaseRepository(repository), IPasswordService
{
    public async Task<ApiResponse> SetFromLinkAsync(SetPasswordRequest request, AccountTokenPurpose purpose, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = await tokens.ConsumeLinkAsync(request.Token, purpose, ct);
        if (account is null || account.DisabledAt is not null)
        {
            return ApiResponse.Fail(AccountErrorCodes.LinkInvalid);
        }

        // Rien n'est encore enregistré : le lien reste utilisable pour un nouvel essai.
        if (!policy.IsAcceptable(request.Password, account.Email))
        {
            return ApiResponse.Fail(AccountErrorCodes.WeakPassword);
        }

        currentUser.SignIn(account.Id, account.Kind, account.EstablishmentId);
        account.ActivatedAt ??= clock.GetUtcNow();
        return await SaveNewPasswordAsync(account, request.Password, exceptSessionId: null, ct)
            ? ApiResponse.Ok()
            : ApiResponse.Fail(AccountErrorCodes.LinkInvalid);
    }

    public async Task<ApiResponse> ChangeAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = await Repository.Track<Account>().SingleAsync(a => a.Id == currentUser.AccountId, ct);
        if (hasher.VerifyHashedPassword(account, account.PasswordHash!, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            return ApiResponse.Fail(AccountErrorCodes.WrongPassword);
        }

        if (!policy.IsAcceptable(request.NewPassword, account.Email))
        {
            return ApiResponse.Fail(AccountErrorCodes.WeakPassword);
        }

        return await SaveNewPasswordAsync(account, request.NewPassword, currentUser.SessionId, ct)
            ? ApiResponse.Ok()
            : ApiResponse.Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task SendLinkAsync(string address, CancellationToken ct)
    {
        var normalized = AccountService.Normalize(address);
        var account = await Repository.Query<Account>()
            .Where(a => a.Email == normalized && a.DisabledAt == null)
            .Where(a => a.Establishment == null || a.Establishment.Status == EstablishmentStatus.Active)
            .Select(a => new { a.Id, a.Email, IsActivated = a.ActivatedAt != null })
            .SingleOrDefaultAsync(ct);
        if (account is null)
        {
            return;
        }

        // Un compte jamais activé reçoit un nouveau lien d'activation : le précédent a pu expirer.
        var purpose = account.IsActivated ? AccountTokenPurpose.PasswordReset : AccountTokenPurpose.Activation;
        var link = await tokens.IssueLinkAsync(account.Id, purpose, ct);
        if (await Repository.SaveAsync(ct) == SaveOutcome.Saved)
        {
            await email.SendAsync(
                account.IsActivated ? EmailTemplates.PasswordReset(account.Email, link) : EmailTemplates.Activation(account.Email, link), ct);
        }
    }

    private async Task<bool> SaveNewPasswordAsync(Account account, string password, Guid? exceptSessionId, CancellationToken ct)
    {
        account.PasswordHash = hasher.HashPassword(account, password);
        account.FailedSignIns = 0;
        account.LockedUntil = null;
        await accounts.RevokeAccessAsync(account.Id, exceptSessionId, ct);
        accounts.Log(account, AuditAction.PasswordChanged);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved;
    }
}
