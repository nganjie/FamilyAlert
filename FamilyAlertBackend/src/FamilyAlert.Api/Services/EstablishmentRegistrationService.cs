using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Entities.Repositories;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

public sealed class EstablishmentRegistrationService(IRepository repository) : BaseRepository(repository), IEstablishmentRegistrationService
{
    public async Task<ApiResponse> RegisterAsync(EstablishmentRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Un robot reçoit la même réponse qu'une personne : il n'apprend pas qu'il a été reconnu.
        if (!string.IsNullOrEmpty(request.Website))
        {
            return ApiResponse.Ok();
        }

        Repository.Add(new Establishment
        {
            Name = request.Name.Trim(),
            Type = request.Type,
            Region = request.Region,
            City = request.City.Trim(),
            Address = Text.TrimToNull(request.Address),
            Phone = PhoneNumbers.Normalize(request.Phone)!,
            Email = AccountService.Normalize(request.Email),
            ApplicantName = request.ApplicantName.Trim(),
            ApplicantPhone = PhoneNumbers.Normalize(request.ApplicantPhone),
            ApplicantEmail = AccountService.Normalize(request.ApplicantEmail),
        });
        await Repository.SaveAsync(ct);
        return ApiResponse.Ok();
    }
}
