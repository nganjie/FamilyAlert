using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed partial class SuperAdminService(
    IRepository repository,
    IAccountService accounts,
    IAccountTokenService tokens,
    IPasswordPolicy policy,
    IPasswordHasher<Account> hasher,
    IEmailSender email,
    TimeProvider clock,
    ILogger<SuperAdminService> logger)
    : BaseRepository(repository), ISuperAdminService
{
    public async Task EnsureFirstAsync(string address, CancellationToken ct)
    {
        var normalized = AccountService.Normalize(address);
        var existing = await Repository.Track<Account>().Where(a => a.Kind == AccountKind.SuperAdmin).ToListAsync(ct);
        if (existing.Exists(a => a.ActivatedAt is not null))
        {
            return;
        }

        var account = existing.Find(a => a.Email == normalized);
        var now = clock.GetUtcNow();
        if (account is not null && await Repository.Query<AccountToken>().AnyAsync(
            t => t.AccountId == account.Id && t.Purpose == AccountTokenPurpose.Activation && t.ConsumedAt == null && t.ExpiresAt > now, ct))
        {
            return;
        }

        account ??= accounts.Create(normalized, AccountKind.SuperAdmin, establishmentId: null);
        var link = await tokens.IssueLinkAsync(account.Id, AccountTokenPurpose.Activation, ct);
        if (await Repository.SaveAsync(ct) != SaveOutcome.Saved)
        {
            LogNotCreated(logger);
            return;
        }

        if (!await email.SendAsync(EmailTemplates.Activation(normalized, link), ct))
        {
            LogNotSent(logger);
        }
    }

    public async Task<SuperAdminChange> SetPasswordAsync(string address, string password, CancellationToken ct)
    {
        var normalized = AccountService.Normalize(address);
        var account = await Repository.Track<Account>().SingleOrDefaultAsync(a => a.Email == normalized, ct);
        if (account is { Kind: not AccountKind.SuperAdmin })
        {
            return SuperAdminChange.UsedByEstablishment;
        }

        if (!policy.IsAcceptable(password, normalized))
        {
            return SuperAdminChange.WeakPassword;
        }

        account ??= accounts.Create(normalized, AccountKind.SuperAdmin, establishmentId: null);
        account.PasswordHash = hasher.HashPassword(account, password);
        account.ActivatedAt ??= clock.GetUtcNow();
        account.DisabledAt = null;
        account.FailedSignIns = 0;
        account.LockedUntil = null;
        await accounts.RevokeAccessAsync(account.Id, exceptSessionId: null, ct);
        tokens.IssueConsolePass(account.Id);
        accounts.Log(account, AuditAction.PasswordChanged);
        return await SaveAsync(ct);
    }

    public async Task<SuperAdminChange> DisableAsync(string address, CancellationToken ct)
    {
        var normalized = AccountService.Normalize(address);
        var all = await Repository.Track<Account>().Where(a => a.Kind == AccountKind.SuperAdmin).ToListAsync(ct);
        if (all.Find(a => a.Email == normalized) is not { } account)
        {
            return SuperAdminChange.NotFound;
        }

        if (!all.Exists(a => a != account && a.ActivatedAt is not null && a.DisabledAt is null))
        {
            return SuperAdminChange.LastActive;
        }

        account.DisabledAt ??= clock.GetUtcNow();
        await accounts.RevokeAccessAsync(account.Id, exceptSessionId: null, ct);
        return await SaveAsync(ct);
    }

    public async Task<IReadOnlyList<SuperAdminSummary>> ListAsync(CancellationToken ct)
        => await Repository.Query<Account>()
            .Where(a => a.Kind == AccountKind.SuperAdmin)
            .OrderBy(a => a.Email)
            .Select(a => new SuperAdminSummary(a.Email, a.ActivatedAt != null, a.DisabledAt != null, a.LastSignInAt))
            .ToListAsync(ct);

    private async Task<SuperAdminChange> SaveAsync(CancellationToken ct)
        => await Repository.SaveAsync(ct) == SaveOutcome.Saved ? SuperAdminChange.Done : SuperAdminChange.Conflict;

    [LoggerMessage(Level = LogLevel.Error, Message = "First super admin not created: SuperAdmin:Email is already used by another account")]
    private static partial void LogNotCreated(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Activation e-mail of the first super admin not sent: use « Mot de passe oublié » with this address to receive a new link")]
    private static partial void LogNotSent(ILogger logger);
}
