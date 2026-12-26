using FamilyAlert.Api.Services;
using FamilyAlert.Models;
using PdfSharp.Pdf.IO;

namespace FamilyAlert.Tests.Services;

/// <summary>Le texte et le QR code de l'affiche sont aussi relus à la main avec des outils externes (docs/TESTING.md).</summary>
public sealed class PosterTests
{
    private static readonly ReleaseContent Content = new(
        "Avis de recherche de proches", "Texte fictif.", "HE-2026-0001", "Hôpital d'exemple", "Douala", "+237600000000");

    [Fact]
    public void Render_ShortText_GivesOneA4Page()
    {
        using var document = Open(Render(Content));

        document.PageCount.ShouldBe(1);
        document.Pages[0].Width.Millimeter.ShouldBe(210, 0.5);
        document.Pages[0].Height.Millimeter.ShouldBe(297, 0.5);
        document.Info.Title.ShouldContain("HE-2026-0001");
    }

    /// <summary>Aucun texte autorisé n'est coupé : la suite va sur d'autres pages.</summary>
    [Fact]
    public void Render_LongestText_ContinuesOnOtherPages()
    {
        var lines = string.Join('\n', Enumerable.Repeat("a", CaseTypeLimits.Body / 2));
        using var document = Open(Render(Content with { Body = lines }));

        document.PageCount.ShouldBeGreaterThan(10);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ŋgɔ Ɓɛlla née Ǝkɔ̀ŋ")]
    public void Render_UnusualText_Succeeds(string body)
        => Render(Content with { Body = body, Title = new string('M', CaseTypeLimits.Title), EstablishmentName = new string('W', 150) })
            .Length.ShouldBeGreaterThan(1000);

    [Fact]
    public async Task Render_InParallel_KeepsPostersApart()
    {
        var posters = await Task.WhenAll(Enumerable.Range(0, 12).Select(i =>
            Task.Run(() => Render(Content with { Reference = $"HE-2026-{i:0000}" }), TestContext.Current.CancellationToken)));

        for (var i = 0; i < posters.Length; i++)
        {
            using var document = Open(posters[i]);
            document.Info.Title.ShouldEndWith($"HE-2026-{i:0000}");
        }
    }

    private static byte[] Render(ReleaseContent content) => PosterRenderer.Render(
        new Poster(content, CaseFamily.Living, new DateTimeOffset(2026, 1, 5, 23, 30, 0, TimeSpan.Zero), "https://site.test/avis/abcdefghjk"));

    private static PdfSharp.Pdf.PdfDocument Open(byte[] content) => PdfReader.Open(new MemoryStream(content), PdfDocumentOpenMode.Import);
}
