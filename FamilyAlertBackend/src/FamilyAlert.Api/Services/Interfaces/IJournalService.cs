using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Lecture du journal de l'établissement connecté (RG-10).</summary>
public interface IJournalService
{
    Task<ApiResponse<JournalPageDto>> SearchAsync(JournalFilter filter, CancellationToken ct);
}
