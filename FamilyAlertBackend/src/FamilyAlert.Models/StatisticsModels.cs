namespace FamilyAlert.Models;

/// <summary>Ce qui est compté sur la page publique d'un avis. Jamais qui, ni avec quel appareil.</summary>
public enum PageCountKind
{
    View,
    WhatsappShare,
    FacebookShare,
    LinkCopy,

    /// <summary>Fenêtre de partage du téléphone.</summary>
    OtherShare,
}

public sealed record CountRequest(PageCountKind Kind);

public sealed record AudienceDto(int Views, int Shares);

/// <summary>Période jusqu'à aujourd'hui, en jours du Cameroun.</summary>
public enum StatisticsPeriod
{
    Month,
    Quarter,
    Year,
}

/// <param name="Start">Premier jour : la suite couvre un jour, une semaine ou un mois selon la période.</param>
public sealed record ViewsPointDto(DateOnly Start, int Views);

public sealed record ClosureCountDto(ClosureReason Reason, int Count);

public sealed record TopReleaseDto(Guid CaseId, string Reference, int Views, int Shares);

/// <summary>Résultats d'un établissement. Aucune donnée nominative (RG-15).</summary>
/// <param name="CasesPublished">Dossiers dont le premier avis a été publié dans la période.</param>
/// <param name="PublicationHours">Médiane entre l'ouverture et la première publication ; vide sans donnée.</param>
/// <param name="DecisionHours">Médiane entre l'envoi et la décision ; vide sans donnée.</param>
/// <param name="CasesOnline">Dossiers en ligne au moins un moment dans la période.</param>
/// <param name="MediaSent">Envois aux médias terminés, réussis ou non.</param>
/// <param name="Closures">Dossiers encore clôturés, du motif le plus fréquent au moins fréquent.</param>
public sealed record StatisticsDto(
    DateOnly From,
    int CasesOpened,
    int CasesPublished,
    double? PublicationHours,
    int Decisions,
    double? DecisionHours,
    int Returns,
    int CasesOnline,
    int FeedbackReceived,
    int FeedbackFromForm,
    int MediaSent,
    int MediaFailed,
    AudienceDto Audience,
    IReadOnlyList<ViewsPointDto> Trend,
    IReadOnlyList<ClosureCountDto> Closures,
    IReadOnlyList<TopReleaseDto> TopReleases);

/// <summary>Totaux de la plateforme, sans détail par établissement.</summary>
/// <param name="ReleasesOnline">Maintenant, comme les établissements.</param>
public sealed record PlatformStatisticsDto(
    DateOnly From,
    int ActiveEstablishments,
    int PendingEstablishments,
    int SuspendedEstablishments,
    int ReleasesOnline,
    int CasesPublished,
    int CasesClosed,
    int RelativesFound,
    int FeedbackReceived,
    AudienceDto Audience);
