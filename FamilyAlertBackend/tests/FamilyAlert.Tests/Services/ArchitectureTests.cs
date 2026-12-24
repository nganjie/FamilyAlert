using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace FamilyAlert.Tests.Services;

/// <summary>Règles de docs/ARCHITECTURE.md vérifiées sur le code source.</summary>
public sealed partial class ArchitectureTests
{
    /// <summary>Services autorisés à lire plusieurs établissements. À compléter avec le tableau de docs/ARCHITECTURE.md.</summary>
    private static readonly string[] AllowedCrossEstablishmentReaders = [];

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

    private static IEnumerable<string> SourceFiles(params string[] projects)
        => projects
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(Sources, p), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [GeneratedRegex(@"FamilyAlertDataContext|IgnoreQueryFilters|ExecuteUpdate|ExecuteDelete|FromSql|SqlQuery")]
    private static partial Regex Bypass();
}
