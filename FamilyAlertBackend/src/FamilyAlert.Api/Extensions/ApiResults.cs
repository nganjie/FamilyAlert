using FamilyAlert.Models;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Api.Extensions;

/// <summary>Donne à chaque refus métier son code HTTP (docs/BACKEND.md).</summary>
public static class ApiResults
{
    private static readonly Dictionary<string, int> Statuses = new(StringComparer.Ordinal)
    {
        [AuthErrorCodes.InvalidCredentials] = StatusCodes.Status401Unauthorized,
        [AuthErrorCodes.AccountDisabled] = StatusCodes.Status403Forbidden,
        [AuthErrorCodes.EstablishmentSuspended] = StatusCodes.Status403Forbidden,
        [AuthErrorCodes.CodeNotSent] = StatusCodes.Status503ServiceUnavailable,
        [AccountErrorCodes.EmailUnavailable] = StatusCodes.Status409Conflict,
        [AccountErrorCodes.EmailLocked] = StatusCodes.Status409Conflict,
        [AccountErrorCodes.AlreadyActivated] = StatusCodes.Status409Conflict,
        [CommonErrorCodes.ConcurrentUpdate] = StatusCodes.Status409Conflict,
        [EstablishmentErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [EstablishmentErrorCodes.AlreadyDecided] = StatusCodes.Status409Conflict,
        [UserErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [UserErrorCodes.LastAdministrator] = StatusCodes.Status409Conflict,
        [UserErrorCodes.CannotDisableSelf] = StatusCodes.Status409Conflict,
        [RoleErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [RoleErrorCodes.NameTaken] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [CaseErrorCodes.Locked] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.TypeLocked] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.NotPending] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.AlreadyDecided] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.NotApproved] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.AlreadyPublished] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.NotOnline] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.NotActive] = StatusCodes.Status409Conflict,
        [CaseErrorCodes.StageChanged] = StatusCodes.Status409Conflict,
        [ReleaseErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [ReleaseErrorCodes.NotOnline] = StatusCodes.Status409Conflict,
        [FeedbackErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [PublicationErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [PublicationErrorCodes.NotRemovable] = StatusCodes.Status409Conflict,
        [PublicationErrorCodes.NotFailed] = StatusCodes.Status409Conflict,
        [MediaContactErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [MediaContactErrorCodes.EmailTaken] = StatusCodes.Status409Conflict,
        [SearchErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [SearchErrorCodes.NotAvailable] = StatusCodes.Status503ServiceUnavailable,
        [SearchErrorCodes.CodeNotSent] = StatusCodes.Status503ServiceUnavailable,
        [SearchErrorCodes.SessionExpired] = StatusCodes.Status401Unauthorized,
        [SearchErrorCodes.Closed] = StatusCodes.Status409Conflict,
        [MatchErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [MatchErrorCodes.AlreadyDecided] = StatusCodes.Status409Conflict,
        [MatchErrorCodes.Expired] = StatusCodes.Status409Conflict,
        [CaseTypeErrorCodes.NotFound] = StatusCodes.Status404NotFound,
        [CaseTypeErrorCodes.NameTaken] = StatusCodes.Status409Conflict,
    };

    /// <summary>Un code absent du tableau est une règle métier refusée : 422.</summary>
    public static ObjectResult ToResult(this ApiResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var status = response.Success
            ? StatusCodes.Status200OK
            : Statuses.GetValueOrDefault(response.ErrorCode ?? string.Empty, StatusCodes.Status422UnprocessableEntity);
        return new ObjectResult(response) { StatusCode = status };
    }
}
