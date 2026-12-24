using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Une instance par requête. Sans connexion, aucune donnée d'établissement n'est accessible.</summary>
public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService, IEstablishmentScope
{
    private AccountKind? accountKind;
    private Guid? ownEstablishmentId;
    private Guid? scopedEstablishmentId;

    public Guid? ActorId { get; private set; }

    public Guid AccountId => ActorId ?? throw new InvalidOperationException("Aucun compte connecté.");

    public Guid? SessionId { get; private set; }

    public Guid? EstablishmentId => scopedEstablishmentId ?? ownEstablishmentId;

    public bool IsSuperAdmin => accountKind == AccountKind.SuperAdmin;

    public IReadOnlyList<Permission> Permissions { get; private set; } = [];

    public ActorType ActorType => accountKind switch
    {
        AccountKind.User => ActorType.User,
        AccountKind.SuperAdmin => ActorType.SuperAdmin,
        _ => accessor.HttpContext is null ? ActorType.System : ActorType.Public,
    };

    public bool Has(Permission permission) => Permissions.Contains(permission);

    public void SignIn(Guid accountId, AccountKind kind, Guid? establishmentId, Guid? sessionId = null)
    {
        ActorId = accountId;
        accountKind = kind;
        ownEstablishmentId = establishmentId;
        SessionId = sessionId;
        Permissions = [];
    }

    public void SetPermissions(IReadOnlyList<Permission> permissions) => Permissions = permissions;

    public async Task<TResult> RunAsync<TResult>(Guid establishmentId, Func<Task<TResult>> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        var previous = scopedEstablishmentId;
        scopedEstablishmentId = establishmentId;
        try
        {
            return await work();
        }
        finally
        {
            scopedEstablishmentId = previous;
        }
    }
}
