using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Api.Services;

public sealed class AccountService(
    IRepository repository,
    ICurrentUserService currentUser,
    ISessionService sessions,
    IAccountTokenService tokens,
    TimeProvider clock)
    : BaseRepository(repository), IAccountService
{
#pragma warning disable CA1308 // La forme de référence d'une adresse est en minuscules : elle est aussi affichée.
    public static string Normalize(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return email.Trim().ToLowerInvariant();
    }
#pragma warning restore CA1308

    public Task<bool> IsEmailTakenAsync(string email, CancellationToken ct)
    {
        var normalized = Normalize(email);
        return Repository.Query<Account>().AnyAsync(a => a.Email == normalized, ct);
    }

    public Account Create(string email, AccountKind kind, Guid? establishmentId)
    {
        var account = new Account { Kind = kind, EstablishmentId = establishmentId, Email = Normalize(email) };
        Repository.Add(account);
        return account;
    }

    public async Task RevokeAccessAsync(Guid accountId, Guid? exceptSessionId, CancellationToken ct)
    {
        await sessions.RevokeAsync(accountId, exceptSessionId, ct);
        await tokens.RevokeAllAsync(accountId, ct);
    }

    public void Log(Account account, AuditAction action)
    {
        ArgumentNullException.ThrowIfNull(account);
        Repository.Add(new AuditLogEntry
        {
            OccurredAt = clock.GetUtcNow(),
            ActorType = currentUser.ActorType,
            ActorId = currentUser.ActorId,
            EstablishmentId = account.EstablishmentId,
            EntityType = nameof(Account),
            EntityId = account.Id,
            Action = action,
            Changes = [],
        });
    }
}
