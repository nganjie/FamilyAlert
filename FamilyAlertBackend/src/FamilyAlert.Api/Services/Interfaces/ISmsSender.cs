namespace FamilyAlert.Api.Services.Interfaces;

public interface ISmsSender
{
    /// <summary>Faux tant qu'aucun fournisseur n'est branché : les demandes de recherche restent fermées.</summary>
    bool IsAvailable { get; }

    /// <summary>Faux si l'envoi a échoué.</summary>
    Task<bool> SendAsync(string phone, string text, CancellationToken ct);
}
