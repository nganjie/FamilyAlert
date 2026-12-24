using System.Security.Claims;
using System.Text;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FamilyAlert.Api.Services;

public sealed class SessionService(
    IRepository repository, ICurrentUserService currentUser, IOptions<JwtOptions> jwt, TimeProvider clock)
    : BaseRepository(repository), ISessionService
{
    public const string SessionClaim = JwtRegisteredClaimNames.Sid;

    private static readonly TimeSpan SharedIdle = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan SharedMaximum = TimeSpan.FromHours(12);
    private static readonly TimeSpan PersonalIdle = TimeSpan.FromDays(7);
    private static readonly TimeSpan PersonalMaximum = TimeSpan.FromDays(30);

    public static SymmetricSecurityKey SigningKey(JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
    }

    public async Task<SessionDto> OpenAsync(Guid accountId, bool isPersonalDevice, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        foreach (var finished in await Repository.Track<AccountSession>()
            .Where(s => s.AccountId == accountId && (s.ExpiresAt <= now || s.RevokedAt != null))
            .ToListAsync(ct))
        {
            Repository.Remove(finished);
        }

        var session = new AccountSession
        {
            AccountId = accountId,
            IsPersonalDevice = isPersonalDevice,
            StartedAt = now,
            ExpiresAt = now + (isPersonalDevice ? PersonalIdle : SharedIdle),
            MaxExpiresAt = now + (isPersonalDevice ? PersonalMaximum : SharedMaximum),
        };
        Repository.Add(session);
        return ToDto(session);
    }

    public async Task<bool> RestoreAsync(Guid accountId, Guid sessionId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var session = await Repository.Query<AccountSession>()
            .Where(s => s.Id == sessionId && s.AccountId == accountId && s.RevokedAt == null && s.ExpiresAt > now)
            .Where(s => s.Account.DisabledAt == null)
            .Where(s => s.Account.Establishment == null || s.Account.Establishment.Status == EstablishmentStatus.Active)
            .Select(s => new { s.Account.Kind, s.Account.EstablishmentId })
            .SingleOrDefaultAsync(ct);
        if (session is null)
        {
            return false;
        }

        currentUser.SignIn(accountId, session.Kind, session.EstablishmentId, sessionId);
        currentUser.SetPermissions(await ReadPermissionsAsync(accountId, ct));
        return true;
    }

    public async Task<IReadOnlyList<Permission>> ReadPermissionsAsync(Guid accountId, CancellationToken ct)
    {
        var permissions = await Repository.Query<UserRole>()
            .Where(r => r.UserId == accountId && r.Role.IsActive)
            .Select(r => r.Role.Permissions)
            .ToListAsync(ct);
        return [.. permissions.SelectMany(p => p).Distinct().Order()];
    }

    public async Task<SessionDto?> RefreshAsync(CancellationToken ct)
    {
        var session = await Repository.Track<AccountSession>()
            .SingleOrDefaultAsync(s => s.Id == currentUser.SessionId && s.RevokedAt == null, ct);
        if (session is null)
        {
            return null;
        }

        var next = clock.GetUtcNow() + (session.IsPersonalDevice ? PersonalIdle : SharedIdle);
        session.ExpiresAt = next < session.MaxExpiresAt ? next : session.MaxExpiresAt;
        var dto = ToDto(session);
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved ? dto : null;
    }

    public async Task RevokeAsync(Guid accountId, Guid? exceptSessionId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        foreach (var session in await Repository.Track<AccountSession>()
            .Where(s => s.AccountId == accountId && s.RevokedAt == null && s.Id != exceptSessionId)
            .ToListAsync(ct))
        {
            session.RevokedAt = now;
        }
    }

    public async Task CloseCurrentAsync(CancellationToken ct)
    {
        var session = await Repository.Track<AccountSession>().SingleAsync(s => s.Id == currentUser.SessionId, ct);
        session.RevokedAt = clock.GetUtcNow();
    }

    private SessionDto ToDto(AccountSession session)
    {
        var token = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, session.AccountId.ToString()),
                new Claim(SessionClaim, session.Id.ToString()),
            ]),
            Expires = session.ExpiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(jwt.Value), SecurityAlgorithms.HmacSha256),
        });
        return new SessionDto(token, clock.GetUtcNow(), session.ExpiresAt, session.MaxExpiresAt);
    }
}
