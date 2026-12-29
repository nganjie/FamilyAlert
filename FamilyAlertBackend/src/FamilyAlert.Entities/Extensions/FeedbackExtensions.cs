using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Entities.Extensions;

public static class FeedbackExtensions
{
    /// <param name="users">Personnes de l'établissement, pour afficher leur nom.</param>
    public static Expression<Func<Feedback, FeedbackDto>> ToDto(IQueryable<User> users) => f => new FeedbackDto(
        f.Id,
        new CaseSummaryDto(
            f.CaseId,
            f.Case.Reference,
            f.Case.CaseType.Name,
            f.Case.CaseType.Family,
            f.Case.FullName,
            f.Case.Nickname,
            f.Case.Sex,
            f.Case.AgeFrom,
            f.Case.AgeTo,
            f.Case.IsAgeEstimated),
        f.Channel,
        f.Relationship,
        f.Summary,
        f.FollowUp,
        f.Status,
        f.Note,
        f.CallerName != null || f.CallerPhone != null,
        f.CreatedAt,
        users.Where(u => u.Id == f.CreatedBy).Select(u => u.Name).FirstOrDefault(),
        f.UpdatedAt,
        users.Where(u => u.Id == f.UpdatedBy).Select(u => u.Name).FirstOrDefault(),
        f.MatchProposalId,
        f.Version);

    /// <summary>Reste à traiter. La clôture classe ce qui l'a précédée. Même règle dans <see cref="CaseExtensions.ToListItem"/>.</summary>
    public static IQueryable<Feedback> Pending(this IQueryable<Feedback> query) => query.Where(f =>
        (f.Status == FeedbackStatus.New || f.Status == FeedbackStatus.ToVerify)
        && (f.Case.Stage != CaseStage.Closed || f.CreatedAt > f.Case.StageChangedAt));

    /// <summary>Le plus ancien d'abord : quelqu'un attend peut-être d'être rappelé.</summary>
    public static IQueryable<Feedback> OldestFirst(this IQueryable<Feedback> query) => query.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id);

    public static IQueryable<Feedback> LatestFirst(this IQueryable<Feedback> query)
        => query.OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id);
}
