using FamilyAlert.Api.Services;
using FamilyAlert.Models;

namespace FamilyAlert.Tests.Services;

public sealed class ReleaseComposerTests
{
    private static readonly PersonValues Living = new(CaseFamily.Living);

    [Theory]
    [InlineData(Sex.Male, "Un homme est admis. Il attend.")]
    [InlineData(Sex.Female, "Une femme est admise. Elle attend.")]
    [InlineData(Sex.Undetermined, "Une personne est admise. Elle attend.")]
    [InlineData(null, "Une personne est admise. Elle attend.")]
    public void Compose_Sex_AgreesAndStartsSentences(Sex? sex, string expected)
        => ReleaseComposer.Compose("{personne} est admis{e}. {il} attend.", Living with { Sex = sex }).ShouldBe(expected);

    [Theory]
    [InlineData(40, null, false, "âge de 40 ans")]
    [InlineData(40, null, true, "âge d'environ 40 ans")]
    [InlineData(30, 40, true, "âge de 30 à 40 ans")]
    [InlineData(1, null, false, "âge de 1 an")]
    [InlineData(0, null, false, "âge de moins d'un an")]
    public void Compose_Age_ReadsNaturally(int from, int? to, bool isEstimated, string expected)
        => ReleaseComposer.Compose("âge de {age}", Living with { Age = new PersonAge(from, to, isEstimated) }).ShouldBe(expected);

    [Theory]
    [InlineData("Douala", "originaire de Douala")]
    [InlineData("Édéa", "originaire d'Édéa")]
    [InlineData("Obala", "originaire d'Obala")]
    public void Compose_BeforeVowel_Elides(string origin, string expected)
        => ReleaseComposer.Compose("originaire de {origine}", Living with { Origin = origin }).ShouldBe(expected);

    [Fact]
    public void Compose_WordEndingInDe_IsNotElided()
        => ReleaseComposer.Compose("aide {origine}", Living with { Origin = "Obala" }).ShouldBe("aide Obala");

    [Fact]
    public void Compose_FirstDayOfMonth_IsWrittenInFrench()
        => ReleaseComposer.Compose("le {date_admission}", Living with { AdmissionDate = new DateOnly(2026, 8, 1) }).ShouldBe("le 1er août 2026");

    [Fact]
    public void Compose_MissingInformation_RemovesTheBracketsAndTheirLine()
    {
        const string Template = "{nom}[, surnom {surnom}] [ici {origine}], présent{e}.\n[Signes : {signes}.]\n\nMerci.";

        ReleaseComposer.Compose(Template, Living with { FullName = "Paul EXEMPLE", Sex = Sex.Male })
            .ShouldBe("M. Paul EXEMPLE, présent.\n\nMerci.");
        ReleaseComposer.Compose(Template, new PersonValues(CaseFamily.Living)
        {
            FullName = "Awa", Sex = Sex.Female, Nickname = "Tantine", Origin = "Édéa", DescriptiveSigns = "robe bleue",
        }).ShouldBe("Mme Awa, surnom Tantine ici Édéa, présente.\nSignes : robe bleue.\n\nMerci.");
    }

    [Fact]
    public void Compose_ValueWithBracesOrBrackets_IsNeverInterpreted()
        => ReleaseComposer.Compose("Vu : {signes}[ et {surnom}]", Living with { DescriptiveSigns = "sac {nom} [bleu]", Nickname = "{e}" })
            .ShouldBe("Vu : sac {nom} [bleu] et {e}");

    [Fact]
    public void Compose_DeathOrDeposit_AgreesWithThePersonOrTheBody()
    {
        var body = new PersonValues(CaseFamily.Deceased) { Sex = Sex.Female, DeathOrDepositDate = new DateOnly(2026, 12, 3) };

        ReleaseComposer.Compose("le corps de {personne}, {deces_ou_depot}", body).ShouldBe("le corps d'une femme, décédée le 3 décembre 2026");
        ReleaseComposer.Compose("le corps, {deces_ou_depot}", body with { IsDeposit = true })
            .ShouldBe("le corps, déposé à la morgue le 3 décembre 2026");
    }

    [Theory]
    [InlineData(Circumstance.RoadAccident)]
    [InlineData(Circumstance.IllnessInPublic)]
    public void Compose_CauseOfDeath_IsNeverWritten(Circumstance circumstance)
        => ReleaseComposer.Compose("Corps[ {circonstance}].", new PersonValues(CaseFamily.Deceased) { Circumstance = circumstance }).ShouldBe("Corps.");

    /// <summary>Les modèles fournis se lisent sans trou, pour chaque sexe, que la fiche soit complète ou minimale.</summary>
    [Fact]
    public void Catalog_EveryTypeAndSex_HasNoHole()
    {
        foreach (var type in DefaultCaseTypes.All(EstablishmentType.PublicHospital))
        {
            ReleaseComposer.Check(type.Title, type.Fields, type.RequiredFields).ShouldBeEmpty(type.Name);
            ReleaseComposer.Check(type.Body, type.Fields, type.RequiredFields).ShouldBeEmpty(type.Name);
            foreach (var sex in Enum.GetValues<Sex>())
            {
                var person = PersonValues.Example(type.Family, new DateOnly(2026, 12, 26)) with { Sex = sex };
                foreach (var fields in new[] { type.Fields, type.RequiredFields })
                {
                    foreach (var template in new[] { type.Title, type.Body })
                    {
                        ReleaseComposer.Compose(template, person.Only(fields)).ShouldNotMatch(@"[\[\]{}\0]|  | [,.]|,,|\.\.|\n\n\n|^[a-z]");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData("{nom} [et {surnom}]", null, null)]
    [InlineData("{personne} admis{e}", null, null)]
    [InlineData("{diagnostic}", TemplateProblemKind.UnknownToken, "{diagnostic}")]
    [InlineData("{notes_internes}", TemplateProblemKind.UnknownToken, "{notes_internes}")]
    [InlineData("[{origine}]", TemplateProblemKind.FieldNotSelected, "{origine}")]
    [InlineData("{surnom}", TemplateProblemKind.OptionalOutsideBrackets, "{surnom}")]
    [InlineData("[urgent]", TemplateProblemKind.BracketsWithoutToken, "[urgent]")]
    [InlineData("[{personne}]", TemplateProblemKind.BracketsWithoutToken, "[{personne}]")]
    [InlineData("[{nom}", TemplateProblemKind.UnbalancedBrackets, null)]
    [InlineData("[{nom} [{surnom}]]", TemplateProblemKind.UnbalancedBrackets, null)]
    [InlineData("{nom", TemplateProblemKind.UnbalancedBrackets, null)]
    [InlineData("nom}", TemplateProblemKind.UnbalancedBrackets, null)]
    [InlineData("Appelez le 6 99 99 99 99.", TemplateProblemKind.PhoneNumber, "6 99 99 99 99")]
    [InlineData("Depuis le 24-12-2026", null, null)]
    public void Check_Template_FindsTheProblem(string template, TemplateProblemKind? kind, string? text)
        => ReleaseComposer.Check(template, [DictionaryField.FullName, DictionaryField.Nickname, DictionaryField.Sex], [DictionaryField.FullName])
            .ShouldBe(kind is { } k ? [new TemplateProblem(k, text)] : []);
}
