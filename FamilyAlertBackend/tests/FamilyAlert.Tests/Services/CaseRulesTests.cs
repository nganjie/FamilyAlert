using FamilyAlert.Api.Services;
using FamilyAlert.Models;

namespace FamilyAlert.Tests.Services;

public sealed class CaseRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 26);

    private static readonly CaseSheetTypeDto Type = new(
        Guid.Empty,
        "Type fictif",
        CaseFamily.Living,
        [
            DictionaryField.FullName, DictionaryField.Sex, DictionaryField.Age, DictionaryField.AdmissionDate, DictionaryField.Circumstance,
            DictionaryField.DescriptiveSigns, DictionaryField.OriginService, DictionaryField.InternalNotes,
        ],
        [DictionaryField.Sex, DictionaryField.AdmissionDate]);

    private static readonly PersonInfoDto Ready = new() { Sex = Sex.Female, AdmissionDate = Today };

    [Theory]
    [InlineData("Hôpital Laquintinie", 142, "HL-2026-0142")]
    [InlineData("Centre de santé de l'Étoile", 1, "CSE-2026-0001")]
    [InlineData("Espoir", 12345, "ESP-2026-12345")]
    [InlineData("Un Deux Trois Quatre Cinq", 7, "UDTQ-2026-0007")]
    [InlineData("---", 7, "FA-2026-0007")]
    public void Reference_UsesInitialsYearAndNumber(string establishment, int number, string expected)
        => CaseReference.Create(establishment, 2026, number).ShouldBe(expected);

    [Fact]
    public void Check_ReadySheet_HasNoProblem()
        => Check(Ready with { FullName = "Xavier EXEMPLE", DescriptiveSigns = "Tatouage X sur le bras, né en 1990" }).ShouldBeEmpty();

    [Fact]
    public void Check_EmptySheet_ListsOnlyRequiredFields()
        => Check(new PersonInfoDto()).ShouldBe(
            [new(CaseProblemKind.MissingField, DictionaryField.Sex), new(CaseProblemKind.MissingField, DictionaryField.AdmissionDate)]);

    [Theory]
    [InlineData("Inconnu")]
    [InlineData("x")]
    [InlineData("NÉANT")]
    [InlineData("N/A")]
    [InlineData("???")]
    public void Check_FillerValue_IsRefused(string name)
        => Check(Ready with { FullName = name }).ShouldBe([new(CaseProblemKind.FillerValue, DictionaryField.FullName)]);

    [Fact]
    public void Check_WrongValues_AreRefused()
    {
        Check(Ready with { AdmissionDate = Today.AddDays(1) }).ShouldBe([new(CaseProblemKind.FutureDate, DictionaryField.AdmissionDate)]);
        Check(Ready with { AgeFrom = 40, AgeTo = 30 }).ShouldBe([new(CaseProblemKind.InvalidAge, DictionaryField.Age)]);
        Check(Ready with { DescriptiveSigns = "Appelez le 699 99 99 99" })
            .ShouldBe([new(CaseProblemKind.PhoneNumber, DictionaryField.DescriptiveSigns)]);
    }

    [Fact]
    public void Check_FieldOutsideTheType_IsIgnored()
        => Check(Ready with { Nickname = "X", BirthDate = Today.AddDays(5) }).ShouldBeEmpty();

    [Fact]
    public void Check_CircumstanceOfAnotherFamily_CountsAsMissing()
        => CaseReview.Check(
                Type with { Family = CaseFamily.Deceased, Fields = [DictionaryField.Circumstance], RequiredFields = [DictionaryField.Circumstance] },
                new PersonInfoDto { Circumstance = Circumstance.RoadAccident },
                null,
                Today)
            .ShouldBe([new(CaseProblemKind.MissingField, DictionaryField.Circumstance)]);

    [Fact]
    public void Check_AdjustedText_RefusesPhoneAndInternalValues()
    {
        var person = Ready with { OriginService = "Réanimation", InternalNotes = "RAS" };

        Check(person, "Admise en REANIMATION, tél. 699999999.").ShouldBe(
            [new(CaseProblemKind.PhoneNumber), new(CaseProblemKind.InternalValue, DictionaryField.OriginService)]);

        // Trop court pour être reconnu sans erreur.
        Check(person, "Une femme embarrassée, RAS.").ShouldBeEmpty();
    }

    [Fact]
    public void ComposeDraft_ShowsWhatIsMissing()
    {
        const string Template = "{personne} de {age}[, dite {surnom}], admise le {date_admission}.";

        ReleaseComposer.ComposeDraft(Template, PersonValues.From(new PersonInfoDto { Sex = Sex.Female }, CaseFamily.Living))
            .ShouldBe("Une femme de …, admise le ….");
    }

    [Fact]
    public void Fingerprint_ChangesWithAnyPartOfTheContent()
    {
        var content = new ReleaseContent("Titre", "Texte", "HF-2026-0001", "Hôpital fictif", "Ville", "+237600000000");
        ReleaseContent[] others =
        [
            content with { Title = "Autre" },
            content with { Body = "Autre" },
            content with { EstablishmentPhone = "+237600000009" },
        ];

        CaseReview.Fingerprint(content).ShouldBe(CaseReview.Fingerprint(content with { }));
        others.Select(CaseReview.Fingerprint).Append(CaseReview.Fingerprint(content)).ShouldBeUnique();
    }

    private static IReadOnlyList<CaseProblem> Check(PersonInfoDto person, string? body = null)
        => CaseReview.Check(Type, person, body is null ? null : new AdjustedText("Titre", body), Today);
}
