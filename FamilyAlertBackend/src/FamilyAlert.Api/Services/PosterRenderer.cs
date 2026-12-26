using System.Reflection;
using System.Text.RegularExpressions;
using FamilyAlert.Models;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using QRCoder;

namespace FamilyAlert.Api.Services;

/// <param name="Url">Adresse de la page publique, portée par le QR code.</param>
public sealed record Poster(ReleaseContent Content, CaseFamily Family, DateTimeOffset PublishedAt, string Url);

/// <summary>Affiche A4 d'un avis. Le titre et le texte validés y sont repris mot pour mot, sans jamais être coupés.</summary>
public static partial class PosterRenderer
{
    private const double Margin = 48;
    private const double HeaderHeight = 96;
    private const double FooterHeight = 176;
    private const double QrSize = 116;
    private const double LineSpacing = 1.4;

    private static readonly string[] Caption = ["Scannez pour lire l'avis", "ou donner une information"];
    private static readonly XBrush Ink = new XSolidBrush(XColor.FromArgb(0x1B, 0x2B, 0x27));
    private static readonly XBrush Muted = new XSolidBrush(XColor.FromArgb(0x4A, 0x5C, 0x57));
    private static readonly XBrush Brand = new XSolidBrush(XColor.FromArgb(0x09, 0x75, 0x68));

    /// <summary>Un décès s'annonce sans couleur vive.</summary>
    private static readonly XBrush Neutral = new XSolidBrush(XColor.FromArgb(0x47, 0x55, 0x52));

    /// <summary>PDFsharp partage ses polices entre les documents : une affiche à la fois.</summary>
    private static readonly Lock Rendering = new();

    static PosterRenderer() => GlobalFontSettings.FontResolver = new EmbeddedFonts();

    public static string FileName(string reference) => $"avis-{reference}.pdf";

    public static byte[] Render(Poster poster)
    {
        ArgumentNullException.ThrowIfNull(poster);
        lock (Rendering)
        {
            using var document = new PdfDocument();
            document.Info.Title = $"{poster.Content.Title} — {poster.Content.Reference}";
            document.Info.Author = poster.Content.EstablishmentName;
            Draw(document, poster);
            using var stream = new MemoryStream();
            document.Save(stream, closeStream: false);
            return stream.ToArray();
        }
    }

    private static void Draw(PdfDocument document, Poster poster)
    {
        var (content, accent) = (poster.Content, poster.Family == CaseFamily.Deceased ? Neutral : Brand);
        var page = document.AddPage();
        page.Size = PdfSharp.PageSize.A4;
        var graphics = XGraphics.FromPdfPage(page);
        try
        {
            var (width, height) = (page.Width.Point - (2 * Margin), page.Height.Point);
            var top = HeaderHeight + 40;
            var bottom = height - FooterHeight - 16;
            DrawHeader(graphics, content, accent, page.Width.Point);
            DrawFooter(graphics, poster, accent, page.Width.Point, height);

            var body = BlankLines().Replace(content.Body.ReplaceLineEndings("\n").Trim(), "\n\n");
            var (title, text, titleSize, textSize) = Fit(graphics, content.Title, body, width, bottom - top);
            var y = top;
            foreach (var (lines, size, isBold) in new[] { (title, titleSize, true), (text, textSize, false) })
            {
                var font = Font(size, isBold);
                foreach (var line in lines)
                {
                    if (y + (size * LineSpacing) > bottom)
                    {
                        graphics.Dispose();
                        page = document.AddPage();
                        page.Size = PdfSharp.PageSize.A4;
                        graphics = XGraphics.FromPdfPage(page);
                        (y, bottom) = (Margin, height - Margin - 24);
                        DrawText(graphics, $"{content.EstablishmentName} · {content.Reference}", Font(10), Muted, Margin, height - Margin - 12);
                    }

                    DrawText(graphics, line, font, Ink, Margin, y);
                    y += size * LineSpacing;
                }

                y += 14;
            }
        }
        finally
        {
            graphics.Dispose();
        }
    }

    private static void DrawHeader(XGraphics graphics, ReleaseContent content, XBrush accent, double pageWidth)
    {
        graphics.DrawRectangle(accent, 0, 0, pageWidth, HeaderHeight);
        var name = Wrap(graphics, content.EstablishmentName, Font(20, isBold: true), pageWidth - (2 * Margin));
        var size = name.Count > 1 ? 14 : 20;
        name = Wrap(graphics, content.EstablishmentName, Font(size, isBold: true), pageWidth - (2 * Margin));
        var y = (HeaderHeight - (name.Count * size * LineSpacing) - 18) / 2;
        foreach (var line in name)
        {
            DrawText(graphics, line, Font(size, isBold: true), XBrushes.White, Margin, y);
            y += size * LineSpacing;
        }

        DrawText(graphics, content.EstablishmentCity, Font(12), XBrushes.White, Margin, y);
    }

    private static void DrawFooter(XGraphics graphics, Poster poster, XBrush accent, double pageWidth, double pageHeight)
    {
        var content = poster.Content;
        var top = pageHeight - FooterHeight;
        graphics.DrawRectangle(accent, Margin, top, pageWidth - (2 * Margin), 2);
        DrawText(graphics, "Vous connaissez cette personne ? Appelez :", Font(13), Ink, Margin, top + 18);
        DrawText(graphics, PhoneNumbers.ToReadable(content.EstablishmentPhone), Font(27, isBold: true), accent, Margin, top + 38);
        DrawText(graphics, $"Référence à donner : {content.Reference}", Font(13, isBold: true), Ink, Margin, top + 84);
        DrawText(graphics, $"Publié le {CameroonTime.LongDate(poster.PublishedAt)}", Font(10), Muted, Margin, top + 106);

        var x = pageWidth - Margin - QrSize;
        DrawQrCode(graphics, poster.Url, x, top + 14);
        var caption = Font(8.5);
        foreach (var (row, line) in Caption.Index())
        {
            var offset = (QrSize - graphics.MeasureString(line, caption).Width) / 2;
            DrawText(graphics, line, caption, Muted, x + offset, top + 14 + QrSize + (row * 11));
        }
    }

    /// <summary>Des carrés pleins, nets à toutes les tailles. La marge blanche du code fait partie de la matrice.</summary>
    private static void DrawQrCode(XGraphics graphics, string url, double x, double y)
    {
        using var code = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var matrix = code.ModuleMatrix;
        var module = QrSize / matrix.Count;
        var path = new XGraphicsPath();
        for (var row = 0; row < matrix.Count; row++)
        {
            for (var column = 0; column < matrix.Count; column++)
            {
                if (matrix[row][column])
                {
                    // Un léger recouvrement évite des filets blancs à l'impression.
                    path.AddRectangle(x + (column * module), y + (row * module), module + 0.05, module + 0.05);
                }
            }
        }

        path.FillMode = XFillMode.Winding;
        graphics.DrawPath(XBrushes.Black, path);
    }

    /// <summary>La plus grande taille qui tient sur la page ; au minimum lisible, le texte continue sur la suivante.</summary>
    private static (List<string> Title, List<string> Text, double TitleSize, double TextSize) Fit(
        XGraphics graphics, string title, string body, double width, double height)
    {
        for (var size = 18.0; ; size--)
        {
            var titleSize = Math.Round(size * 1.6);
            var titleLines = Wrap(graphics, title, Font(titleSize, isBold: true), width);
            var lines = Wrap(graphics, body, Font(size), width);
            var needed = (((titleLines.Count * titleSize) + (lines.Count * size)) * LineSpacing) + 14;
            if (needed <= height || size <= 11)
            {
                return (titleLines, lines, titleSize, size);
            }
        }
    }

    private static List<string> Wrap(XGraphics graphics, string text, XFont font, double width)
    {
        bool Fits(string line) => graphics.MeasureString(line, font).Width <= width;
        var lines = new List<string>();
        foreach (var paragraph in text.Split('\n'))
        {
            var line = string.Empty;
            foreach (var word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                var longer = line.Length == 0 ? word : $"{line} {word}";
                if (Fits(longer))
                {
                    line = longer;
                    continue;
                }

                if (line.Length > 0)
                {
                    lines.Add(line);
                }

                // Un mot plus long que la ligne est coupé, plutôt que perdu dans la marge.
                line = word;
                while (!Fits(line))
                {
                    var length = line.Length - 1;
                    while (length > 1 && !Fits(line[..length]))
                    {
                        length--;
                    }

                    lines.Add(line[..length]);
                    line = line[length..];
                }
            }

            lines.Add(line);
        }

        return lines;
    }

    private static void DrawText(XGraphics graphics, string text, XFont font, XBrush brush, double x, double y)
        => graphics.DrawString(text, font, brush, new XPoint(x, y), XStringFormats.TopLeft);

    private static XFont Font(double size, bool isBold = false)
        => new(EmbeddedFonts.Family, size, isBold ? XFontStyleEx.Bold : XFontStyleEx.Regular);

    [GeneratedRegex(@"\n[ \t]*(\n[ \t]*)+")]
    private static partial Regex BlankLines();

    private sealed class EmbeddedFonts : IFontResolver
    {
        public const string Family = "NotoSans";

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
            => new(isBold ? $"{Family}-Bold.ttf" : $"{Family}-Regular.ttf");

        public byte[] GetFont(string faceName)
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(faceName)!;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
