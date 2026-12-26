using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities.Extensions;

public static class EstablishmentExtensions
{
    public static Expression<Func<Establishment, EstablishmentListItemDto>> ToListItem { get; } = e => new EstablishmentListItemDto(
        e.Id, e.Name, e.Type, e.Region, e.City, e.Status, e.CreatedAt);

    public static Expression<Func<Establishment, EstablishmentDetailDto>> ToDetail { get; } = e => new EstablishmentDetailDto(
        e.Id,
        e.Name,
        e.Type,
        e.Region,
        e.City,
        e.Address,
        e.Phone,
        e.Email,
        e.Status,
        e.DecisionReason,
        e.DecidedAt,
        e.CreatedAt,
        e.ApplicantName,
        e.ApplicantPhone,
        e.ApplicantEmail,
        e.Version);

    public static Expression<Func<Establishment, EstablishmentProfileDto>> ToProfile { get; } = e => new EstablishmentProfileDto(
        e.Id, e.Name, e.Type, e.Region, e.City, e.Address, e.Phone, e.Email, e.AllowsSelfApproval, e.QuietDays, e.Version);

    public static IQueryable<Establishment> Search(this IQueryable<Establishment> query, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return query;
        }

        var pattern = SearchPattern.Contains(text);
        return query.Where(e =>
            EF.Functions.ILike(e.Name, pattern, SearchPattern.Escape) || EF.Functions.ILike(e.City, pattern, SearchPattern.Escape));
    }

    /// <summary>Demandes à examiner d'abord, la plus ancienne en tête ; puis les autres, de la plus récente à la plus ancienne.</summary>
    public static IQueryable<Establishment> ToReviewFirst(this IQueryable<Establishment> query)
        => query
            .OrderByDescending(e => e.Status == EstablishmentStatus.Pending)
            .ThenBy(e => e.Status == EstablishmentStatus.Pending ? e.CreatedAt : (DateTimeOffset?)null)
            .ThenByDescending(e => e.CreatedAt)
            .ThenBy(e => e.Id);
}
