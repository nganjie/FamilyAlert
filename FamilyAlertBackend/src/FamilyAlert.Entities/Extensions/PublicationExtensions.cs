using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Entities.Extensions;

public static class PublicationExtensions
{
    /// <param name="users">Personnes de l'établissement, pour afficher leur nom.</param>
    public static Expression<Func<Publication, ChannelPublicationDto>> ToDto(IQueryable<User> users) => p => new ChannelPublicationDto(
        p.Id,
        p.Release.Number,
        p.Channel,
        p.MediaName,
        p.State,
        p.DoneAt ?? p.CreatedAt,
        users.Where(u => u.Id == p.CreatedBy).Select(u => u.Name).FirstOrDefault(),
        p.RemovalState,
        p.RemovedAt,
        p.State == DeliveryState.Done
            && p.RemovalState != DeliveryState.Done
            && (p.Release.Status != ReleaseStatus.Published || p.Case.Stage != CaseStage.Active),
        p.State == DeliveryState.Failed
            && p.RemovalState == null
            && p.Release.Status == ReleaseStatus.Published
            && p.Case.Stage == CaseStage.Active);

    /// <summary>Diffusions qui occupent leur canal : même règle que l'index unique.</summary>
    public static IQueryable<Publication> Current(this IQueryable<Publication> query)
        => query.Where(p => p.State != DeliveryState.Cancelled && (p.RemovalState == null || p.RemovalState != DeliveryState.Done));

    /// <summary>Faites, mais pour un avis qui n'est plus en cours.</summary>
    public static IQueryable<Publication> ToRemove(this IQueryable<Publication> query)
        => query.Current().Where(p => p.State == DeliveryState.Done
            && (p.Release.Status != ReleaseStatus.Published || p.Case.Stage != CaseStage.Active));
}
