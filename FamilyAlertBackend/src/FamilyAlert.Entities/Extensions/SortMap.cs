using System.Linq.Expressions;
using FamilyAlert.Entities.Data;

namespace FamilyAlert.Entities.Extensions;

/// <summary>
/// Tris permis pour une entité, sous la forme « champ » ou « -champ » (décroissant). Un champ inconnu applique le tri
/// par défaut. L'identifiant termine toujours l'ordre, pour une pagination stable.
/// </summary>
public sealed class SortMap<T>(string defaultSort)
    where T : EntityBase
{
    private readonly Dictionary<string, Func<IQueryable<T>, bool, IOrderedQueryable<T>>> sorts = new(StringComparer.Ordinal);

    public SortMap<T> Add<TKey>(string field, Expression<Func<T, TKey>> key)
    {
        sorts.Add(field, (query, descending) => descending ? query.OrderByDescending(key) : query.OrderBy(key));
        return this;
    }

    public IQueryable<T> Apply(IQueryable<T> query, string? sort)
    {
        var requested = Parse(sort);
        var (field, descending) = sorts.ContainsKey(requested.Field) ? requested : Parse(defaultSort);
        var ordered = sorts[field](query, descending);
        return descending ? ordered.ThenByDescending(e => e.Id) : ordered.ThenBy(e => e.Id);
    }

    private static (string Field, bool Descending) Parse(string? sort)
        => sort?.StartsWith('-') == true ? (sort[1..], true) : (sort ?? string.Empty, false);
}
