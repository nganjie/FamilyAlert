using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Services;

public sealed class SearchTokenService(IRepository repository, IOptions<JwtOptions> jwt, TimeProvider clock)
    : BaseRepository(repository), ISearchTokenService
{
    public const int MaxCodeAttempts = 5;

    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    public async Task<string?> IssueCodeAsync(SearchRequest search, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(search);
        var now = clock.GetUtcNow();
        var since = now.AddDays(-1);
        var sent = await Repository.Query<SearchToken>().CountAsync(
            t => t.Purpose == SearchTokenPurpose.Code && t.IssuedAt > since && t.SearchRequest.RequesterPhone == search.RequesterPhone, ct);
        if (sent >= SearchLimits.MaxCodesPerDay)
        {
            return null;
        }

        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        Repository.Add(new SearchToken
        {
            SearchRequestId = search.Id,
            Purpose = SearchTokenPurpose.Code,
            Hash = HashCode(search.Id, code),
            IssuedAt = now,
            ExpiresAt = now + CodeLifetime,
        });
        return code;
    }

    public async Task<bool> VerifyCodeAsync(Guid searchId, string code, CancellationToken ct)
    {
        // Un nouveau code remplace le précédent.
        var last = await Repository.Track<SearchToken>()
            .Where(t => t.SearchRequestId == searchId && t.Purpose == SearchTokenPurpose.Code)
            .OrderByDescending(t => t.IssuedAt)
            .ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(ct);
        var now = clock.GetUtcNow();
        if (last is null || last.ConsumedAt is not null || last.ExpiresAt <= now || last.Attempts >= MaxCodeAttempts)
        {
            return false;
        }

        var isValid = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(last.Hash), Encoding.ASCII.GetBytes(HashCode(searchId, code)));
        last.Attempts++;
        if (isValid)
        {
            last.ConsumedAt = now;
        }

        return await Repository.SaveAsync(ct) == SaveOutcome.Saved && isValid;
    }

    public string OpenSession(Guid searchId)
    {
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow();
        Repository.Add(new SearchToken
        {
            SearchRequestId = searchId,
            Purpose = SearchTokenPurpose.Session,
            Hash = Hash(token),
            IssuedAt = now,
            ExpiresAt = now + SessionLifetime,
        });
        return token;
    }

    public async Task<Guid?> FindSessionAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        var hash = Hash(token);
        var now = clock.GetUtcNow();
        return await Repository.Query<SearchToken>()
            .Where(t => t.Hash == hash && t.Purpose == SearchTokenPurpose.Session && t.ExpiresAt > now)
            .Select(t => (Guid?)t.SearchRequestId)
            .FirstOrDefaultAsync(ct);
    }

    private static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Un code n'a qu'un million de valeurs : sans clé secrète, son empreinte se retrouverait aussitôt.</summary>
    private string HashCode(Guid searchId, string code)
        => Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(jwt.Value.SigningKey), Encoding.UTF8.GetBytes($"search-code:{searchId}:{code}")));
}
