using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authorization;

namespace FamilyAlert.Api.Extensions;

/// <summary>Exige une permission dans l'établissement de l'utilisateur. S'il y en a plusieurs, une seule suffit.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(params Permission[] permissions)
    : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public IReadOnlyList<Permission> Permissions { get; } = permissions;

    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}

/// <summary>Réservé au superadmin.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SuperAdminOnlyAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}

public sealed class PermissionHandler(ICurrentUserService currentUser) : AuthorizationHandler<RequirePermissionAttribute>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, RequirePermissionAttribute requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);
        if (requirement.Permissions.Any(currentUser.Has))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class SuperAdminHandler(ICurrentUserService currentUser) : AuthorizationHandler<SuperAdminOnlyAttribute>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SuperAdminOnlyAttribute requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (currentUser.IsSuperAdmin)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
