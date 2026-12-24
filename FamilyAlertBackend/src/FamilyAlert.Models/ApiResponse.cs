using System.Text.Json.Serialization;

namespace FamilyAlert.Models;

/// <summary>
/// Enveloppe commune de toutes les réponses de l'API. Un refus porte un <see cref="ErrorCode"/> stable
/// (ex. « release.already_decided ») : c'est l'interface qui compose le texte affiché.
/// </summary>
public class ApiResponse
{
    public bool Success { get; init; }

    public string? ErrorCode { get; init; }

    /// <summary>Précisions par champ, pour une requête mal formée.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string[]>? Details { get; init; }

    public static ApiResponse Ok() => new() { Success = true };

    public static ApiResponse Fail(string errorCode, IReadOnlyDictionary<string, string[]>? details = null)
        => new() { ErrorCode = errorCode, Details = details };
}

public sealed class ApiResponse<T> : ApiResponse
{
    /// <summary>Donnée demandée. En cas de refus, peut contenir l'élément en cause.</summary>
    public T? Data { get; init; }

    public static ApiResponse<T> Ok(T data) => new() { Success = true, Data = data };

    public static ApiResponse<T> Fail(string errorCode, IReadOnlyDictionary<string, string[]>? details = null, T? data = default)
        => new() { ErrorCode = errorCode, Details = details, Data = data };
}
