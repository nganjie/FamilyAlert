using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace FamilyAlert.Models;

/// <summary>Téléphones au format international. Un numéro camerounais de 9 chiffres reçoit l'indicatif +237.</summary>
public static partial class PhoneNumbers
{
    public static string? Normalize(string? value)
    {
        var compact = Separators().Replace(value ?? string.Empty, string.Empty);
        if (Local().IsMatch(compact))
        {
            return $"+237{compact}";
        }

        if (compact.StartsWith("00", StringComparison.Ordinal))
        {
            compact = $"+{compact[2..]}";
        }

        return International().IsMatch(compact) ? compact : null;
    }

    /// <summary>Un numéro camerounais se lit par paires ; les autres restent tels quels.</summary>
    public static string ToReadable(string phone) => Cameroonian().Replace(phone, "+237 $1 $2 $3 $4 $5");

    [GeneratedRegex(@"^\+237([0-9])([0-9]{2})([0-9]{2})([0-9]{2})([0-9]{2})\z")]
    private static partial Regex Cameroonian();

    [GeneratedRegex(@"[\s.\-()]")]
    private static partial Regex Separators();

    [GeneratedRegex(@"^[26][0-9]{8}\z")]
    private static partial Regex Local();

    [GeneratedRegex(@"^\+[1-9][0-9]{7,14}\z")]
    private static partial Regex International();
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class PhoneNumberAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is null || PhoneNumbers.Normalize(value as string) is not null;
}
