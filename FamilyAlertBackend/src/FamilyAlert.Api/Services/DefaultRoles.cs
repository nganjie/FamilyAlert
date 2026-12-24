using FamilyAlert.Entities.Data;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Rôles créés avec un établissement (DA-02 §2.3). Il peut ensuite les renommer et changer leurs permissions.</summary>
internal static class DefaultRoles
{
    public static Role Administration() => new() { Name = "Administration", Permissions = [Permission.Administer] };

    public static Role[] Others() =>
    [
        new()
        {
            Name = "Publication",
            Permissions = Permissions.Normalize(
            [
                Permission.ViewCallerContacts,
                Permission.EditCases,
                Permission.SubmitReleases,
                Permission.PublishReleases,
                Permission.WithdrawPublications,
                Permission.RecordFeedback,
                Permission.ReviewMatches,
                Permission.CloseCases,
            ]),
        },
        new() { Name = "Validation", Permissions = Permissions.Normalize([Permission.ViewCallerContacts, Permission.ApproveReleases]) },
        new() { Name = "Consultation", Permissions = [Permission.ReadCases] },
    ];
}
