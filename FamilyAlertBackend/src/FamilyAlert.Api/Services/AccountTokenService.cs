using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class AccountTokenService(
    IRepository repository, IOptions<JwtOptions> jwt, IOptions<SiteOptions> site, TimeProvider clock)
    : BaseRepository(repository), IAccountTokenService
{
    public const int MaxCodeAttempts = 5;

    public static readonly TimeSpan ConsolePassLifetime = TimeSpan.FromMinutes(15);

    private static readonly TimeSpan ActivationLifetime = TimeSpan.FromHours(72);
    private static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan DeviceLifetime = TimeSpan.FromDays(30);

    private readonly string baseUrl = site.Value.BaseUrl.TrimEnd('/');

    public async Task<string> IssueLinkAsync(Guid accountId, AccountTokenPurpose purpose, CancellationToken ct)
    {
        await RemoveAsync(accountId, purpose, ct);
        var token = NewSecret();
        Repository.Add(new AccountToken
        {
            AccountId = accountId,
            Purpose = purpose,
            Hash = Hash(token),
            ExpiresAt = clock.GetUtcNow() + (purpose == AccountTokenPurpose.Activation ? ActivationLifetime : PasswordResetLifetime),
        });

        // Après « # », le jeton n'est jamais envoyé au serveur du site ni écrit dans ses journaux.
        var page = purpose == AccountTokenPurpose.Activation ? "activation" : "nouveau-mot-de-passe";
        return $"{baseUrl}/{page}#{token}";
    }

    public async Task<Account?> ConsumeLinkAsync(string token, AccountTokenPurpose purpose, CancellationToken ct)
    {
        var hash = Hash(token);
        var now = clock.GetUtcNow();
        var found = await Repository.Track<AccountToken>()
            .Include(t => t.Account)
            .SingleOrDefaultAsync(t => t.Hash == hash && t.Purpose == purpose && t.ConsumedAt == null && t.ExpiresAt > now, ct);
        if (found is null)
        {
            return null;
        }

        found.ConsumedAt = now;
        return found.Account;
    }

    public async Task<(Guid ChallengeId, string Code)> IssueCodeAsync(Guid accountId, CancellationToken ct)
    {
        await RemoveAsync(accountId, AccountTokenPurpose.DeviceCode, ct);
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var challenge = new AccountToken
        {
            AccountId = accountId,
            Purpose = AccountTokenPurpose.DeviceCode,
            Hash = HashCode(accountId, code),
            ExpiresAt = clock.GetUtcNow() + CodeLifetime,
        };
        Repository.Add(challenge);
        return (challenge.Id, code);
    }

    public async Task<Guid?> VerifyCodeAsync(Guid challengeId, string code, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var challenge = await Repository.Track<AccountToken>().SingleOrDefaultAsync(
            t => t.Id == challengeId
                && t.Purpose == AccountTokenPurpose.DeviceCode
                && t.ConsumedAt == null
                && t.ExpiresAt > now
                && t.Attempts < MaxCodeAttempts,
            ct);
        if (challenge is null)
        {
            return null;
        }

        var isValid = CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(challenge.Hash), Encoding.ASCII.GetBytes(HashCode(challenge.AccountId, code)));
        challenge.Attempts++;
        if (isValid)
        {
            challenge.ConsumedAt = now;
        }

        var accountId = challenge.AccountId;
        return await Repository.SaveAsync(ct) == SaveOutcome.Saved && isValid ? accountId : null;
    }

    public void IssueConsolePass(Guid accountId)
        => Repository.Add(new AccountToken
        {
            AccountId = accountId,
            Purpose = AccountTokenPurpose.ConsolePass,
            Hash = Hash(NewSecret()),
            ExpiresAt = clock.GetUtcNow() + ConsolePassLifetime,
        });

    public async Task<bool> ConsumeConsolePassAsync(Guid accountId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var pass = await Repository.Track<AccountToken>().FirstOrDefaultAsync(
            t => t.AccountId == accountId && t.Purpose == AccountTokenPurpose.ConsolePass && t.ConsumedAt == null && t.ExpiresAt > now, ct);
        if (pass is null)
        {
            return false;
        }

        pass.ConsumedAt = now;
        return true;
    }

    public string TrustDevice(Guid accountId)
    {
        var token = NewSecret();
        Repository.Add(new TrustedDevice { AccountId = accountId, Hash = Hash(token), ExpiresAt = clock.GetUtcNow() + DeviceLifetime });
        return token;
    }

    public async Task<bool> IsTrustedDeviceAsync(Guid accountId, string? deviceToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(deviceToken))
        {
            return false;
        }

        var hash = Hash(deviceToken);
        var now = clock.GetUtcNow();
        return await Repository.Query<TrustedDevice>().AnyAsync(d => d.Hash == hash && d.AccountId == accountId && d.ExpiresAt > now, ct);
    }

    public async Task RevokeAllAsync(Guid accountId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        foreach (var token in await Repository.Track<AccountToken>().Where(t => t.AccountId == accountId && t.ConsumedAt == null).ToListAsync(ct))
        {
            token.ConsumedAt ??= now;
        }

        foreach (var device in await Repository.Track<TrustedDevice>().Where(d => d.AccountId == accountId).ToListAsync(ct))
        {
            Repository.Remove(device);
        }
    }

    private static string NewSecret() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    private static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Un code n'a qu'un million de valeurs : sans clé secrète, son empreinte se retrouverait aussitôt.</summary>
    private string HashCode(Guid accountId, string code)
        => Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(jwt.Value.SigningKey), Encoding.UTF8.GetBytes($"device-code:{accountId}:{code}")));

    private async Task RemoveAsync(Guid accountId, AccountTokenPurpose purpose, CancellationToken ct)
    {
        foreach (var token in await Repository.Track<AccountToken>().Where(t => t.AccountId == accountId && t.Purpose == purpose).ToListAsync(ct))
        {
            Repository.Remove(token);
        }
    }
}
