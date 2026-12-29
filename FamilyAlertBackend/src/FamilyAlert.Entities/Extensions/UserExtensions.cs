using System.Linq.Expressions;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyAlert.Entities.Extensions;

public static class UserExtensions
{
    private static readonly SortMap<User> Sorts = new SortMap<User>("name")
        .Add("name", u => u.Name)
        .Add("created_at", u => u.CreatedAt)
        .Add("last_sign_in_at", u => u.Account.LastSignInAt);

    public static Expression<Func<User, UserListItemDto>> ToListItem { get; } = u => new UserListItemDto(
        u.Id,
        u.Name,
        u.Phone,
        u.Account.Email,
        u.Account.DisabledAt != null ? UserState.Disabled : u.Account.ActivatedAt == null ? UserState.Invited : UserState.Active,
        u.Account.LastSignInAt,
        u.Roles.OrderBy(r => r.Role.Name).Select(r => new RoleRefDto(r.RoleId, r.Role.Name, r.Role.IsActive)).ToList());

    public static IQueryable<User> Search(this IQueryable<User> query, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return query;
        }

        var pattern = SearchPattern.Contains(text);
        return query.Where(u =>
            EF.Functions.ILike(u.Name, pattern, SearchPattern.Escape) || EF.Functions.ILike(u.Account.Email, pattern, SearchPattern.Escape));
    }

    public static IQueryable<User> WithRole(this IQueryable<User> query, Guid? roleId)
        => roleId is null ? query : query.Where(u => u.Roles.Any(r => r.RoleId == roleId));

    public static IQueryable<User> InState(this IQueryable<User> query, UserState? state) => state switch
    {
        UserState.Disabled => query.Where(u => u.Account.DisabledAt != null),
        UserState.Invited => query.Where(u => u.Account.DisabledAt == null && u.Account.ActivatedAt == null),
        UserState.Active => query.Where(u => u.Account.DisabledAt == null && u.Account.ActivatedAt != null),
        _ => query,
    };

    public static IQueryable<User> Sort(this IQueryable<User> query, string? sort) => Sorts.Apply(query, sort);

    /// <summary>
    /// Utilisateurs qui peuvent réellement administrer : compte activé, non désactivé, avec un rôle actif qui le permet.
    /// </summary>
    /// <param name="exceptRoleId">Rôle à ne pas compter, parce qu'il va perdre cette permission.</param>
    public static IQueryable<User> Administrators(this IQueryable<User> query, Guid? exceptRoleId = null)
        => query.InState(UserState.Active).Where(u => u.Roles.Any(r =>
            r.RoleId != exceptRoleId && r.Role.IsActive && r.Role.Permissions.Contains(Permission.Administer)));

    /// <summary>Utilisateurs dont le compte est actif et dont un rôle actif donne cette permission.</summary>
    public static IQueryable<User> AllowedTo(this IQueryable<User> query, Permission permission)
        => query.InState(UserState.Active).Where(u => u.Roles.Any(r => r.Role.IsActive && r.Role.Permissions.Contains(permission)));
}
