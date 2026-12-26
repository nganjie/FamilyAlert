using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace FamilyAlert.Tests.Services;

/// <summary>Règles de docs/ARCHITECTURE.md vérifiées sur le code source.</summary>
public sealed partial class ArchitectureTests
{
    /// <summary>Services autorisés à lire plusieurs établissements. À compléter avec le tableau de docs/ARCHITECTURE.md.</summary>
    private static readonly string[] AllowedCrossEstablishmentReaders =
    [
        "MatchingService", "NotificationSender", "PlatformStatisticsService", "PublicationSender", "PublicFeedbackService",
        "PublicReleaseService", "SearchModerationService",
    ];

    private static readonly string Sources = Path.GetFullPath(Path.Combine(SourceDirectory(), "../../../src"));

    [Fact]
    public void QueryAcrossEstablishments_IsCalledOnlyByAllowedServices()
    {
        var callers = SourceFiles("FamilyAlert.Api", "FamilyAlert.Entities")
            .Where(f => Path.GetFileName(f) is not ("IRepository.cs" or "Repository.cs"))
            .Where(f => File.ReadAllText(f).Contains("QueryAcrossEstablishments", StringComparison.Ordinal))
            .Select(f => Path.GetFileNameWithoutExtension(f));

        callers.ShouldBe(AllowedCrossEstablishmentReaders, ignoreOrder: true);
    }

    /// <summary>Services qui agissent dans un établissement qui n'est pas celui de l'utilisateur.</summary>
    [Fact]
    public void EstablishmentScope_IsUsedOnlyByAllowedServices()
        => ServicesMatching(EstablishmentScope())
            .Where(f => f is not ("IEstablishmentScope" or "CurrentUserService" or "ServiceCollectionExtensions"))
            .ShouldBe(["EstablishmentReviewService", "MatchingService", "NotificationSender", "PublicationSender", "PublicFeedbackService"], ignoreOrder: true);

    /// <summary>Ces tables n'ont pas de filtre d'établissement : une lecture ailleurs contournerait l'isolation.</summary>
    [Fact]
    public void Accounts_AreReadOnlyByAccountServices()
        => ServicesMatching(AccountQuery()).ShouldBe(
            ["AccountService", "AccountTokenService", "AuthService", "MeService", "PasswordService", "SessionService", "SuperAdminService"],
            ignoreOrder: true);

    /// <summary>Le compteur écrit en SQL, sans le contrôle d'établissement du contexte.</summary>
    [Fact]
    public void PageCounter_IsUsedOnlyByPublicReleaseService()
        => ServicesMatching(PageCounterUse())
            .Where(f => f is not ("IPageCounter" or "PageCounterStore" or "PageCounter" or "ServiceCollectionExtensions"))
            .ShouldBe(["PublicReleaseService"]);

    [Fact]
    public void Services_NeverBypassRepository()
    {
        var offenders = SourceFiles("FamilyAlert.Api")
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Extensions{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => Bypass().IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetFileName(f));

        offenders.ShouldBeEmpty();
    }

    [Fact]
    public void SourceFiles_AreFound()
        => SourceFiles("FamilyAlert.Api", "FamilyAlert.Entities").ShouldNotBeEmpty();

    private static IEnumerable<string> ServicesMatching(Regex pattern)
        => SourceFiles("FamilyAlert.Api", "FamilyAlert.Entities")
            .Where(f => pattern.IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetFileNameWithoutExtension(f));

    private static IEnumerable<string> SourceFiles(params string[] projects)
        => projects
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(Sources, p), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [GeneratedRegex(@"FamilyAlertDataContext|IgnoreQueryFilters|ExecuteUpdate|ExecuteDelete|FromSql|SqlQuery")]
    private static partial Regex Bypass();

    [GeneratedRegex("IPageCounter")]
    private static partial Regex PageCounterUse();

    [GeneratedRegex("IEstablishmentScope")]
    private static partial Regex EstablishmentScope();

    [GeneratedRegex(@"(Query|Track|QueryAcrossEstablishments)<(Account|AccountSession|AccountToken|TrustedDevice)>")]
    private static partial Regex AccountQuery();
}
