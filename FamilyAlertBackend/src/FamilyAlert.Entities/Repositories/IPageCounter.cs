using FamilyAlert.Models;

namespace FamilyAlert.Entities.Repositories;

/// <summary>
/// Seule écriture hors de <see cref="IRepository"/> : deux visiteurs au même instant doivent compter tous les deux,
/// ce qu'une lecture suivie d'une écriture ne garantit pas.
/// </summary>
public interface IPageCounter
{
    Task AddAsync(Guid establishmentId, Guid caseId, DateOnly day, PageCountKind kind, CancellationToken ct);
}
