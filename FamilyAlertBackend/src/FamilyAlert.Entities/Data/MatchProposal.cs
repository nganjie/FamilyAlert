using FamilyAlert.Models;

namespace FamilyAlert.Entities.Data;

/// <summary>Rapprochement entre une demande et un dossier : une piste à vérifier. Un couple n'est proposé qu'une fois (RG-26).</summary>
public sealed class MatchProposal : EstablishmentEntity, IVersioned
{
    public required Guid SearchRequestId { get; init; }

    public SearchRequest SearchRequest { get; private set; } = null!;

    public required Guid CaseId { get; init; }

    public Case Case { get; private set; } = null!;

    public required int Score { get; set; }

    /// <summary>À remplacer, jamais à modifier sur place.</summary>
    public required IReadOnlyList<MatchCriterion> Criteria { get; set; }

    /// <summary>Jamais <see cref="MatchStatus.Expired"/> : cet état se déduit à la lecture.</summary>
    public MatchStatus Status { get; set; } = MatchStatus.Proposed;

    public Guid? DecidedBy { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    public string? Comment { get; set; }

    public uint Version { get; private set; }
}

/// <summary>Réglages du moteur, sur une seule ligne. Absente : <see cref="Default"/>.</summary>
public sealed class MatchingSettings : AuditableEntity, IVersioned
{
    public static readonly Guid SingleId = new("0193f000-0000-7000-8000-000000000001");

    public static MatchingSettingsDto Default { get; } = new(60, 3, [0, 1, 3, 7, 14, 30, 60, 90]);

    public required int Threshold { get; set; }

    public required int ProposalsPerAnalysis { get; set; }

    public required List<int> AnalysisDays { get; set; }

    public uint Version { get; private set; }
}

/// <summary>Jusqu'où les dossiers nouveaux ou modifiés ont été comparés aux demandes actives.</summary>
public sealed class MatchingCursor : EntityBase
{
    public static readonly Guid SingleId = new("0193f000-0000-7000-8000-000000000002");

    public required DateTimeOffset CasesUntil { get; set; }
}
