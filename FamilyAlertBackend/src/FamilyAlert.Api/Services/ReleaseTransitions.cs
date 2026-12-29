using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

internal static class ReleaseTransitions
{
    public static void Withdraw(this ReleaseVersion release, WithdrawalReason reason, string? comment, DateTimeOffset at, Guid by)
    {
        release.Status = ReleaseStatus.Withdrawn;
        release.WithdrawnAt = at;
        release.WithdrawnBy = by;
        release.WithdrawalReason = reason;
        release.WithdrawalComment = comment;
        release.SearchText = null;
    }
}
