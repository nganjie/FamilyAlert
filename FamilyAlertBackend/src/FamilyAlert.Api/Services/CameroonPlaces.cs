using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Régions et villes principales, pour rapprocher deux lieux écrits librement.</summary>
public static class CameroonPlaces
{
    private static readonly Dictionary<Region, string[]> Names = new()
    {
        [Region.Adamawa] = ["adamaoua", "ngaoundere", "meiganga", "tibati", "banyo", "tignere"],
        [Region.Centre] = ["yaounde", "mbalmayo", "obala", "bafia", "eseka", "akonolinga", "nanga eboko", "monatele", "mfou", "ntui"],
        [Region.East] = ["bertoua", "batouri", "abong mbang", "yokadouma", "belabo", "garoua boulai"],
        [Region.FarNorth] = ["extreme nord", "maroua", "kousseri", "mokolo", "mora", "yagoua", "kaele"],
        [Region.Littoral] = ["littoral", "douala", "edea", "nkongsamba", "loum", "mbanga", "yabassi", "melong"],
        [Region.North] = ["garoua", "guider", "poli", "tchollire", "figuil"],
        [Region.NorthWest] = ["nord ouest", "bamenda", "kumbo", "wum", "nkambe", "fundong", "ndop"],
        [Region.South] = ["ebolowa", "kribi", "sangmelima", "ambam", "djoum"],
        [Region.SouthWest] = ["sud ouest", "buea", "limbe", "kumba", "tiko", "mamfe", "mundemba"],
        [Region.West] = ["bafoussam", "dschang", "mbouda", "foumban", "foumbot", "bafang", "bangangte", "bandjoun", "baham"],
    };

    /// <summary>Points cardinaux : seulement si c'est tout le texte, car « nord » est aussi dans « extrême nord ».</summary>
    private static readonly Dictionary<string, Region> ExactNames = new(StringComparer.Ordinal)
    {
        ["centre"] = Region.Centre,
        ["est"] = Region.East,
        ["nord"] = Region.North,
        ["sud"] = Region.South,
        ["ouest"] = Region.West,
    };

    public static Region? FindRegion(string? place)
    {
        if (place is null)
        {
            return null;
        }

        var text = TextNormalizer.Simplify(place);
        var bare = text.Replace("region ", string.Empty, StringComparison.Ordinal);
        foreach (var article in new[] { "de l ", "du ", "de " })
        {
            bare = bare.StartsWith(article, StringComparison.Ordinal) ? bare[article.Length..] : bare;
        }

        if (ExactNames.TryGetValue(bare, out var exact))
        {
            return exact;
        }

        // Le nom le plus long gagne : « garoua boulai » n'est pas « garoua ».
        var padded = $" {text} ";
        return Names
            .SelectMany(r => r.Value, (r, name) => (Region: (Region?)r.Key, Name: name))
            .Where(x => padded.Contains($" {x.Name} ", StringComparison.Ordinal))
            .OrderByDescending(x => x.Name.Length)
            .Select(x => x.Region)
            .FirstOrDefault();
    }
}
