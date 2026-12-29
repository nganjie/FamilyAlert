using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class AuthService(
    IRepository repository,
    ICurrentUserService currentUser,
    ISessionService sessions,
    IAccountTokenService tokens,
    IAccountService accounts,
    IEmailSender email,
    IPasswordHasher<Account> hasher,
    TimeProvider clock)
    : BaseRepository(repository), IAuthService
{
    public const int MaxFailures = 5;

    private const int MaxTries = 3;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    /// <summary>Empreinte d'un mot de passe aléatoire : un e-mail inconnu coûte le même calcul qu'un e-mail connu.</summary>
    private static readonly string DecoyHash = new PasswordHasher<Account>().HashPassword(null!, Guid.NewGuid().ToString());

    public async Task<ApiResponse<SignInDto>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Deux connexions simultanées sur un même compte se gênent : la seconde relit le compte et recommence.
        for (var attempt = 0; attempt < MaxTries; attempt++)
        {
            if (await TryLoginAsync(request, ct) is { } response)
            {
                return response;
            }
        }

        return Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task<ApiResponse<SignInDto>> VerifyDeviceAsync(VerifyDeviceRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await tokens.VerifyCodeAsync(request.ChallengeId, request.Code, ct) is not { } accountId)
        {
            return Fail(AuthErrorCodes.CodeInvalid);
        }

        var account = await Repository.Track<Account>().Include(a => a.Establishment).SingleAsync(a => a.Id == accountId, ct);
        if (Refusal(account) is { } code)
        {
            return Fail(code);
        }

        currentUser.SignIn(account.Id, account.Kind, account.EstablishmentId);
        var deviceToken = tokens.TrustDevice(account.Id);
        return await OpenSessionAsync(account, request.IsPersonalDevice, deviceToken, ct) ?? Fail(CommonErrorCodes.ConcurrentUpdate);
    }

    public async Task LogoutAsync(CancellationToken ct)
    {
        await sessions.CloseCurrentAsync(ct);
        accounts.Log(await Repository.Query<Account>().SingleAsync(a => a.Id == currentUser.AccountId, ct), AuditAction.SignedOut);
        await Repository.SaveAsync(ct);
    }

    private static ApiResponse<SignInDto> Fail(string code) => ApiResponse<SignInDto>.Fail(code);

    private static string? Refusal(Account account)
    {
        if (account.DisabledAt is not null)
        {
            return AuthErrorCodes.AccountDisabled;
        }

        return account.Establishment is { Status: not EstablishmentStatus.Active } ? AuthErrorCodes.EstablishmentSuspended : null;
    }

    /// <summary>Rien si le compte a été modifié entre-temps.</summary>
    private async Task<ApiResponse<SignInDto>?> TryLoginAsync(LoginRequest request, CancellationToken ct)
    {
        var address = AccountService.Normalize(request.Email);
        var account = await Repository.Track<Account>().Include(a => a.Establishment).SingleOrDefaultAsync(a => a.Email == address, ct);
        var check = hasher.VerifyHashedPassword(account!, account?.PasswordHash ?? DecoyHash, request.Password);
        if (account?.PasswordHash is null || account.LockedUntil > clock.GetUtcNow())
        {
            return Fail(AuthErrorCodes.InvalidCredentials);
        }

        if (check == PasswordVerificationResult.Failed)
        {
            return await RecordFailureAsync(account, ct) ? Fail(AuthErrorCodes.InvalidCredentials) : null;
        }

        if (Refusal(account) is { } code)
        {
            return Fail(code);
        }

        account.FailedSignIns = 0;
        account.LockedUntil = null;
        if (check == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = hasher.HashPassword(account, request.Password);
        }

        currentUser.SignIn(account.Id, account.Kind, account.EstablishmentId);
        var needsCode = currentUser.IsSuperAdmin
            || (await sessions.ReadPermissionsAsync(account.Id, ct)).Any(Permissions.Sensitive.Contains);
        if (!needsCode || await tokens.IsTrustedDeviceAsync(account.Id, request.DeviceToken, ct))
        {
            return await OpenSessionAsync(account, request.IsPersonalDevice, deviceToken: null, ct);
        }

        return await tokens.ConsumeConsolePassAsync(account.Id, ct)
            ? await OpenSessionAsync(account, request.IsPersonalDevice, tokens.TrustDevice(account.Id), ct)
            : await SendCodeAsync(account, ct);
    }

    private async Task<bool> RecordFailureAsync(Account account, CancellationToken ct)
    {
        account.FailedSignIns++;
        if (account.FailedSignIns >= MaxFailures)
        {
            account.FailedSignIns = 0;
            account.LockedUntil = clock.GetUtcNow() + LockDuration;
        }

        accounts.Log(account, AuditAction.SignInFailed);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved;
    }

    private async Task<ApiResponse<SignInDto>?> SendCodeAsync(Account account, CancellationToken ct)
    {
        var (challengeId, code) = await tokens.IssueCodeAsync(account.Id, ct);
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            return null;
        }

        return await email.SendAsync(EmailTemplates.DeviceCode(account.Email, code), ct)
            ? ApiResponse<SignInDto>.Ok(new SignInDto(SignInStatus.CodeRequired, ChallengeId: challengeId))
            : Fail(AuthErrorCodes.CodeNotSent);
    }

    private async Task<ApiResponse<SignInDto>?> OpenSessionAsync(
        Account account, bool isPersonalDevice, string? deviceToken, CancellationToken ct)
    {
        var session = await sessions.OpenAsync(account.Id, isPersonalDevice, ct);
        account.LastSignInAt = clock.GetUtcNow();
        accounts.Log(account, AuditAction.SignedIn);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved
            ? ApiResponse<SignInDto>.Ok(new SignInDto(SignInStatus.SignedIn, session, DeviceToken: deviceToken))
            : null;
    }
}
