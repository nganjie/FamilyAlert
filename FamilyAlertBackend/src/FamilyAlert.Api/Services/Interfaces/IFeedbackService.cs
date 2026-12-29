using FamilyAlert.Models;

namespace FamilyAlert.Api.Services.Interfaces;

/// <summary>Informations reçues, vues par l'établissement.</summary>
public interface IFeedbackService
{
    Task<ApiResponse<PaginatedResponse<FeedbackDto>>> SearchAsync(FeedbackFilter filter, CancellationToken ct);

    /// <summary>Les plus anciens retours à traiter ; vide pour qui ne peut pas les traiter.</summary>
    Task<FeedbackToDoDto> ListToDoAsync(int count, CancellationToken ct);

    Task<ApiResponse<IReadOnlyList<FeedbackDto>>> ListAsync(Guid caseId, CancellationToken ct);

    Task<ApiResponse<FeedbackDto>> RecordAsync(Guid caseId, RecordFeedbackRequest request, CancellationToken ct);

    Task<ApiResponse<FeedbackDto>> HandleAsync(Guid id, HandleFeedbackRequest request, CancellationToken ct);

    /// <summary>Coordonnées de l'appelant. La consultation est journalisée (RG-10).</summary>
    Task<ApiResponse<CallerContactDto>> ViewContactAsync(Guid id, CancellationToken ct);
}
