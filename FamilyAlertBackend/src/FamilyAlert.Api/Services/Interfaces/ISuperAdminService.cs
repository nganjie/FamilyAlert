namespace FamilyAlert.Api.Services.Interfaces;

public interface ISuperAdminService
{
    /// <summary>Crée le premier superadmin, ou lui renvoie un lien si le précédent a expiré sans servir.</summary>
    Task EnsureFirstAsync(string address, CancellationToken ct);
}
