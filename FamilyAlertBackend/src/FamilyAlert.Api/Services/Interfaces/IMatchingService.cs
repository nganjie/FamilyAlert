namespace FamilyAlert.Api.Services.Interfaces;

public interface IMatchingService
{
    /// <summary>Un passage : analyses arrivées à échéance, dossiers nouveaux ou modifiés, puis effacement.</summary>
    Task RunDueAsync(CancellationToken ct);
}
