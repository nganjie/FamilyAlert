using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities.Extensions;

public static class PaginationExtensions
{
    /// <summary>
    /// Lit une page et le total. La requête doit déjà être triée, par un ordre qui se termine par l'identifiant
    /// (voir <see cref="SortMap{T}"/>), sinon une ligne peut apparaître sur deux pages.
    /// </summary>
    public static async Task<PaginatedResponse<T>> PaginateAsync<T>(this IQueryable<T> query, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(page);

        var offset = Math.Max(page.Offset, 0);
        var limit = Math.Clamp(page.Limit, 1, PageRequest.MaxLimit);
        var total = await query.CountAsync(ct);
        var data = offset < total ? await query.Skip(offset).Take(limit).ToListAsync(ct) : [];

        return new PaginatedResponse<T>(new PageMeta(offset, limit, total), data);
    }
}
