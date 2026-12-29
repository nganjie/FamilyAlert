using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

public interface IPasswordService
{
    /// <summary>Choisit le mot de passe depuis un lien d'activation ou de réinitialisation.</summary>
    Task<ApiResponse> SetFromLinkAsync(SetPasswordRequest request, AccountTokenPurpose purpose, CancellationToken ct);

    Task<ApiResponse> ChangeAsync(ChangePasswordRequest request, CancellationToken ct);

    /// <summary>Envoie un lien si l'adresse a un compte utilisable. Appelé en tâche de fond.</summary>
    Task SendLinkAsync(string address, CancellationToken ct);
}
