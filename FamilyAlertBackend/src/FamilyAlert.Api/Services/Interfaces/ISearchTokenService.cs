using FamilyAlert.Entities.Data;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Codes SMS et sessions du demandeur.</summary>
public interface ISearchTokenService
{
    /// <summary>Prépare un code ; rien si ce numéro en a déjà trop reçu aujourd'hui.</summary>
    Task<string?> IssueCodeAsync(SearchRequest search, CancellationToken ct);

    /// <summary>Vérifie le dernier code et enregistre l'essai.</summary>
    Task<bool> VerifyCodeAsync(Guid searchId, string code, CancellationToken ct);

    /// <summary>Prépare une session et rend son jeton.</summary>
    string OpenSession(Guid searchId);

    Task<Guid?> FindSessionAsync(string? token, CancellationToken ct);
}
