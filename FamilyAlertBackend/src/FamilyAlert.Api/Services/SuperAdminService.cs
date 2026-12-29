using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed partial class SuperAdminService(
    IRepository repository,
    IAccountService accounts,
    IAccountTokenService tokens,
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

    [LoggerMessage(Level = LogLevel.Error, Message = "First super admin not created: SuperAdmin:Email is already used by another account")]
    private static partial void LogNotCreated(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Activation e-mail of the first super admin not sent: use « Mot de passe oublié » with this address to receive a new link")]
    private static partial void LogNotSent(ILogger logger);
}
