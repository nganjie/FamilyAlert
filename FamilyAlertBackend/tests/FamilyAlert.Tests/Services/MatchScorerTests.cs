using FamilyAlert.Api.Services;
using FamilyAlert.Models;

namespace FamilyAlert.Tests.Services;

public sealed class MatchScorerTests
{
    private const int Threshold = 60;

    private static readonly DateOnly Today = new(2026, 6, 1);

    private static readonly ComparableCase Case = new(
        Guid.NewGuid(), Guid.NewGuid(), CaseFamily.Living, "Ngono Fictif Paul", null, Sex.Male, 40, 45, null, "Bafoussam",
        new DateOnly(2026, 5, 20), null, "Chemise rouge, cicatrice", "Douala", Region.Littoral);

    private static readonly SearchedPersonDto Person = new()
    {
        FullName = "Paul Ngono Fictif",
        Sex = Sex.Male,
        Age = 42,
        Origin = "bafoussam",
        LastNewsDate = new DateOnly(2026, 5, 18),
        LastCity = "DOUALA",
        DescriptiveSigns = "cicatrice et chemises rouges",
    };

    private static readonly SearchedPersonDto Nobody = new();

    [Fact]
    public void SamePerson_ScoresAHundred()
    {
        var score = MatchScorer.Compare(Person, Case, Today).ShouldNotBeNull();

        score.Score.ShouldBe(100);
        score.Criteria.Where(c => c.MaxPoints > 0).ShouldAllBe(c => c.Result == MatchResult.Match);
    }

    [Fact]
    public void ContraryFacts_RuleTheCaseOut()
    {
        MatchScorer.Compare(Person with { Sex = Sex.Female }, Case, Today).ShouldBeNull();
        MatchScorer.Compare(Person with { Situation = AssumedSituation.Deceased }, Case, Today).ShouldBeNull();
        MatchScorer.Compare(Person with { Age = 61 }, Case, Today).ShouldBeNull();
        MatchScorer.Compare(Person with { LastNewsDate = new DateOnly(2026, 5, 24) }, Case, Today).ShouldBeNull();
        MatchScorer.Compare(Person with { LastNewsDate = new DateOnly(2026, 5, 23) }, Case, Today).ShouldNotBeNull();
        MatchScorer.Compare(Person with { Sex = Sex.Undetermined, Situation = AssumedSituation.Living }, Case, Today).ShouldNotBeNull();
    }

    [Theory]
    [InlineData("Paul Ngono", true)]
    [InlineData("NGONO Fictif", true)]
    [InlineData("Paule Ngonno Fictif", true)]
    [InlineData("Paul Mbarga Autre", false)]
    [InlineData("Paul", false)]
    [InlineData("Ali Bello", false)]
    public void Name_ToleratesSpellingButNotAnotherName(string name, bool isLikely)
    {
        var score = MatchScorer.Compare(new SearchedPersonDto { FullName = name, Age = 60 }, Case with { AgeFrom = 45 }, Today);
        var points = score?.Criteria.Single(c => c.Kind == MatchCriterionKind.FullName).Points ?? 0;
        (points >= 20).ShouldBe(isLikely, $"{points} points");
    }

    [Theory]
    [InlineData("Ousmanou", "Usmanu")]
    [InlineData("Tchoupo", "Tchupo")]
    [InlineData("Éléonore", "Eleonor")]
    [InlineData("Ngo Bakary", "Bakari Ngo")]
    public void Names_ThatSoundTheSame_AreClose(string a, string b)
    {
        NameMatcher.Compare(a, b).ShouldBeGreaterThan(0.9);
        NameMatcher.Compare(b, a).ShouldBe(NameMatcher.Compare(a, b), 0.0001);
    }

    [Theory]
    [InlineData("Ali", "Aly")]
    [InlineData("Marie", "Mbarga")]
    [InlineData("", "Paul")]
    public void Names_ThatDiffer_AreNot(string a, string b) => NameMatcher.Compare(a, b).ShouldBe(0);

    /// <summary>Même âge, même ville, même période : cela décrit trop de monde.</summary>
    [Fact]
    public void TwoUnknownPeople_StayUnderTheThreshold()
    {
        var unknown = Case with { FullName = null, Origin = null, DescriptiveSigns = null };
        var score = MatchScorer.Compare(Person with { FullName = null, Origin = null, DescriptiveSigns = null }, unknown, Today).ShouldNotBeNull();

        score.Score.ShouldBeLessThan(Threshold);

        // Le même signe distinctif en plus suffit à faire une piste.
        MatchScorer.Compare(Person with { FullName = null }, Case with { FullName = null }, Today)!.Score.ShouldBeGreaterThanOrEqualTo(Threshold);
    }

    [Fact]
    public void Nickname_IsComparedWithTheFullNameToo()
    {
        var alias = MatchScorer.Compare(new SearchedPersonDto { Nickname = "Ngono" }, Case, Today).ShouldNotBeNull();
        alias.Criteria.ShouldHaveSingleItem().ShouldBe(new MatchCriterion(MatchCriterionKind.Nickname, MatchResult.Match, 15, 15));

        // Un surnom absent du nom complet ne prouve rien.
        MatchScorer.Compare(new SearchedPersonDto { Nickname = "Tonton" }, Case, Today).ShouldBeNull();
    }

    [Fact]
    public void Age_UsesTheRangeOrTheBirthDate()
    {
        AgePoints(Case, 50).ShouldBe(15);
        AgePoints(Case, 53).ShouldBe(7);
        AgePoints(Case, 58).ShouldBe(0);
        AgePoints(Case with { AgeFrom = null, AgeTo = null, BirthDate = new DateOnly(1990, 6, 2) }, 40).ShouldBe(15);
        AgePoints(Case with { AgeFrom = null, AgeTo = null, BirthDate = new DateOnly(1990, 6, 2) }, 41).ShouldBe(7);
    }

    [Theory]
    [InlineData("Dschang", 5)]
    [InlineData("région de l'Ouest", 5)]
    [InlineData("Kribi", 0)]
    [InlineData("Village inconnu", null)]
    public void Origin_IsComparedByRegionWhenItIsKnown(string origin, int? points)
        => MatchScorer.Compare(new SearchedPersonDto { FullName = "Paul Ngono", Origin = origin }, Case, Today)!
            .Criteria.SingleOrDefault(c => c.Kind == MatchCriterionKind.Origin)?.Points.ShouldBe(points ?? -1);

    [Theory]
    [InlineData("Garoua Boulai", Region.East)]
    [InlineData("Garoua", Region.North)]
    [InlineData("Extrême-Nord", Region.FarNorth)]
    [InlineData("Nord", Region.North)]
    [InlineData("quartier Biyem-Assi, Yaoundé", Region.Centre)]
    [InlineData("à l'est de la ville", null)]
    public void Region_IsFoundInFreeText(string text, Region? expected) => CameroonPlaces.FindRegion(text).ShouldBe(expected);

    [Fact]
    public void Description_MustAllowRecognisingSomeone()
    {
        MatchScorer.IsComparable(Nobody).ShouldBeFalse();
        MatchScorer.IsComparable(Nobody with { Age = 40, Sex = Sex.Male, DescriptiveSigns = "chemise" }).ShouldBeFalse();
        MatchScorer.IsComparable(Nobody with { Age = 40, LastRegion = Region.Centre }).ShouldBeTrue();
        MatchScorer.IsComparable(Nobody with { Nickname = "Tonton" }).ShouldBeTrue();
        MatchScorer.Compare(Nobody, Case, Today).ShouldBeNull();
    }

    private static int AgePoints(ComparableCase candidate, int age)
        => MatchScorer.Compare(new SearchedPersonDto { FullName = "Paul Ngono", Age = age }, candidate, Today)!
            .Criteria.Single(c => c.Kind == MatchCriterionKind.Age).Points;
}
