using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Entities.Extensions;

public static class ReleaseExtensions
{
    private const int ExcerptLength = 220;

    public static Expression<Func<ReleaseVersion, PublicReleaseListItemDto>> ToPublicListItem { get; } = v => Summarize(
        v.Case.PublicCode!, v.Content, v.Establishment.Region, v.Case.CaseType.Family, v.PublishedAt!.Value);

    public static Expression<Func<ReleaseVersion, PublicReleaseDto>> ToPublic { get; } = v => new PublicReleaseDto(
        v.Content, v.Case.CaseType.Family, v.PublishedAt!.Value);

    /// <summary>Seule définition de ce que le public peut voir (RG-21).</summary>
    public static IQueryable<ReleaseVersion> VisibleToPublic(this IQueryable<ReleaseVersion> query)
        => query.Where(v => 
            v.Status == ReleaseStatus.Published
            && v.Case.Stage == CaseStage.Active
            && v.Establishment.Status == EstablishmentStatus.Active);

    /// <param name="words">Mots déjà simplifiés, comme <see cref="ReleaseVersion.SearchText"/>.</param>
    public static IQueryable<ReleaseVersion> WithWords(this IQueryable<ReleaseVersion> query, IEnumerable<string> words)
        => words.Aggregate(query, (found, word) => found.Where(v => v.SearchText!.Contains(word)));

    public static IQueryable<ReleaseVersion> Matching(this IQueryable<ReleaseVersion> query, PublicReleaseFilter filter, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var since = filter.Days is { } days ? now.AddDays(-days) : (DateTimeOffset?)null;
        return query.Where(v =>
            (filter.Region == null || v.Establishment.Region == filter.Region)
            && (filter.Establishment == null || v.EstablishmentId == filter.Establishment)
            && (filter.Family == null || v.Case.CaseType.Family == filter.Family)
            && (since == null || v.PublishedAt >= since));
    }

    public static IQueryable<ReleaseVersion> LatestPublishedFirst(this IQueryable<ReleaseVersion> query)
        => query.OrderByDescending(v => v.PublishedAt).ThenBy(v => v.Id);

    /// <summary>Le contenu est du JSON : la base le rend entier, ses parties se lisent ici.</summary>
    private static PublicReleaseListItemDto Summarize(
        string code, ReleaseContent content, Region region, CaseFamily family, DateTimeOffset publishedAt) => new(
            code,
            content.Title,
            Excerpt(content.Body),
            content.Reference,
            content.EstablishmentName,
            content.EstablishmentCity,
            region,
            family,
            publishedAt);

    private static string Excerpt(string body)
    {
        var line = string.Join(' ', body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= ExcerptLength)
        {
            return line;
        }

        var end = line.LastIndexOf(' ', ExcerptLength);
        return $"{line[..(end > 0 ? end : ExcerptLength)]}…";
    }
}
