using System.ComponentModel.DataAnnotations;

namespace FamilyAlert.Models;

/// <summary>Par où l'information est arrivée.</summary>
public enum FeedbackChannel
{
    Call,
    Message,
    Visit,
    OnlineComment,

    /// <summary>« J'ai une information ». Choisi par le système seulement.</summary>
    PublicForm,

    /// <summary>Demande de recherche jugée plausible. Choisi par le système seulement.</summary>
    Match,
}

public enum FeedbackStatus
{
    New,
    ToVerify,
    Conclusive,
    Inconclusive,
}

/// <summary>Suite à donner.</summary>
public enum FollowUp
{
    CallBack,
    Summon,
    Forward,
    None,
}

/// <summary>Lien supposé du visiteur avec la personne.</summary>
public enum Relationship
{
    Family,
    Friend,
    Neighbour,
    Colleague,
    Other,
}

public static class FeedbackLimits
{
    public const int Summary = 500;
    public const int Name = 120;
    public const int Phone = 20;
}

/// <param name="Consent">Accord pour être recontacté au sujet de cet avis (RP-13).</param>
/// <param name="Website">Champ piège, invisible à l'écran : seul un robot le remplit.</param>
public sealed record PublicFeedbackRequest(
    Relationship Relationship,
    [Required, StringLength(FeedbackLimits.Summary, MinimumLength = 5)] string Message,
    [Required, StringLength(FeedbackLimits.Name, MinimumLength = 2)] string Name,
    [Required, PhoneNumber] string Phone,
    bool Consent,
    [StringLength(250)] string? Website = null);

/// <param name="Id">Identifiant choisi par l'écran : renvoyer la demande n'enregistre pas un second appel.</param>
public sealed record RecordFeedbackRequest(
    FeedbackChannel Channel,
    [Required, StringLength(FeedbackLimits.Summary)] string Summary,
    FollowUp FollowUp,
    [StringLength(FeedbackLimits.Name)] string? CallerName = null,
    [PhoneNumber] string? CallerPhone = null,
    Guid? Id = null);

/// <param name="Version">Version lue du retour.</param>
public sealed record HandleFeedbackRequest(
    FollowUp FollowUp, FeedbackStatus Status, uint Version, [StringLength(FeedbackLimits.Summary)] string? Note = null);

/// <param name="Pending">Seulement ce qui reste à traiter.</param>
public sealed record FeedbackFilter(bool Pending = true, int Offset = 0, int Limit = PageRequest.DefaultLimit) : PageRequest(Offset, Limit);

/// <summary>De quoi reconnaître un dossier dans une liste.</summary>
public sealed record CaseSummaryDto(
    Guid Id,
    string Reference,
    string TypeName,
    CaseFamily Family,
    string? FullName,
    string? Nickname,
    Sex? Sex,
    int? AgeFrom,
    int? AgeTo,
    bool IsAgeEstimated);

/// <param name="HasContact">Des coordonnées existent ; elles se demandent à part.</param>
/// <param name="CreatedBy">Vide pour le formulaire public.</param>
/// <param name="MatchId">Piste d'où vient l'information.</param>
public sealed record FeedbackDto(
    Guid Id,
    CaseSummaryDto Case,
    FeedbackChannel Channel,
    Relationship? Relationship,
    string Summary,
    FollowUp? FollowUp,
    FeedbackStatus Status,
    string? Note,
    bool HasContact,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    Guid? MatchId,
    uint Version);

public sealed record CallerContactDto(string? Name, string? Phone);

public sealed record FeedbackToDoDto(int Total, IReadOnlyList<FeedbackDto> Feedbacks);
