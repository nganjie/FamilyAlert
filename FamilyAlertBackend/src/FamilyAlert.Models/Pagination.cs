namespace FamilyAlert.Models;

/// <summary>Page demandée. Les valeurs hors limites sont ramenées dans l'intervalle permis par le serveur.</summary>
public record PageRequest(int Offset = 0, int Limit = PageRequest.DefaultLimit)
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;
}

public sealed record PageMeta(int Offset, int Limit, int Total);

public sealed record PaginatedResponse<T>(PageMeta Meta, IReadOnlyList<T> Data);
