using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Âge exact, estimé, ou tranche si <paramref name="To"/> est renseigné.</summary>
public sealed record PersonAge(int From, int? To = null, bool IsEstimated = false);

/// <summary>Informations publiables d'une fiche. Une information inconnue reste vide (RG-03).</summary>
public sealed record PersonValues(CaseFamily Family)
{
    public string? FullName { get; init; }

    public string? Nickname { get; init; }

    public Sex? Sex { get; init; }

    public PersonAge? Age { get; init; }

    public DateOnly? BirthDate { get; init; }

    public string? Origin { get; init; }

    public DateOnly? AdmissionDate { get; init; }

    public DateOnly? CareEndDate { get; init; }

    public DateOnly? DeathOrDepositDate { get; init; }

    /// <summary>Le corps a été déposé à la morgue : <see cref="DeathOrDepositDate"/> n'est pas la date du décès.</summary>
    public bool IsDeposit { get; init; }

    public DateOnly? DispositionDeadline { get; init; }

    public Circumstance? Circumstance { get; init; }

    public string? DescriptiveSigns { get; init; }

    public static PersonValues From(PersonInfoDto person, CaseFamily family)
    {
        ArgumentNullException.ThrowIfNull(person);
        return new PersonValues(family)
        {
            FullName = person.FullName,
            Nickname = person.Nickname,
            Sex = person.Sex,
            Age = person.AgeFrom is { } from ? new PersonAge(from, person.AgeTo, person.IsAgeEstimated) : null,
            BirthDate = person.BirthDate,
            Origin = person.Origin,
            AdmissionDate = person.AdmissionDate,
            CareEndDate = person.CareEndDate,
            DeathOrDepositDate = person.DeathOrDepositDate,
            IsDeposit = person.IsDeposit,
            DispositionDeadline = person.DispositionDeadline,
            Circumstance = person.Circumstance,
            DescriptiveSigns = person.DescriptiveSigns,
        };
    }

    /// <summary>La même fiche, avec ces seuls champs.</summary>
    public PersonValues Only(IReadOnlyCollection<DictionaryField> fields)
    {
        return new PersonValues(Family)
        {
            FullName = fields.Contains(DictionaryField.FullName) ? FullName : null,
            Nickname = fields.Contains(DictionaryField.Nickname) ? Nickname : null,
            Sex = fields.Contains(DictionaryField.Sex) ? Sex : null,
            Age = fields.Contains(DictionaryField.Age) ? Age : null,
            BirthDate = fields.Contains(DictionaryField.BirthDate) ? BirthDate : null,
            Origin = fields.Contains(DictionaryField.Origin) ? Origin : null,
            AdmissionDate = fields.Contains(DictionaryField.AdmissionDate) ? AdmissionDate : null,
            CareEndDate = fields.Contains(DictionaryField.CareEndDate) ? CareEndDate : null,
            DeathOrDepositDate = fields.Contains(DictionaryField.DeathOrDepositDate) ? DeathOrDepositDate : null,
            IsDeposit = IsDeposit,
            DispositionDeadline = fields.Contains(DictionaryField.DispositionDeadline) ? DispositionDeadline : null,
            Circumstance = fields.Contains(DictionaryField.Circumstance) ? Circumstance : null,
            DescriptiveSigns = fields.Contains(DictionaryField.DescriptiveSigns) ? DescriptiveSigns : null,
        };
    }

    /// <summary>Personne fictive qui montre tous les champs d'une famille dans un aperçu.</summary>
    public static PersonValues Example(CaseFamily family, DateOnly today) => family == CaseFamily.Living
        ? new PersonValues(family)
        {
            FullName = "Awa EXEMPLE",
            Nickname = "Tantine",
            Sex = Models.Sex.Female,
            Age = new PersonAge(40, IsEstimated: true),
            BirthDate = today.AddYears(-40),
            Origin = "Édéa",
            AdmissionDate = today.AddDays(-4),
            CareEndDate = today.AddDays(-1),
            Circumstance = Models.Circumstance.RoadAccident,
            DescriptiveSigns = "robe bleue, sac noir",
        }
        : new PersonValues(family)
        {
            FullName = "Paul EXEMPLE",
            Nickname = "Grand Paul",
            Sex = Models.Sex.Male,
            Age = new PersonAge(30, 40),
            BirthDate = today.AddYears(-35),
            Origin = "Édéa",
            DeathOrDepositDate = today.AddDays(-4),
            IsDeposit = true,
            DispositionDeadline = today.AddDays(30),
            Circumstance = Models.Circumstance.FoundInPublic,
            DescriptiveSigns = "chemise blanche, montre au poignet gauche",
        };
}
