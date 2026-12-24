using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Services;

/// <summary>10 caractères au minimum, sans règle de composition ; refus des mots de passe courants ou tirés de l'e-mail.</summary>
public sealed class PasswordPolicy : IPasswordPolicy
{
    public const int MinimumLength = 10;
    public const int MaximumLength = 128;

    private static readonly Lazy<HashSet<string>> CommonPasswords = new(Load);

    public bool IsAcceptable(string password, string email)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(email);

        var local = email.Split('@')[0];
        return password.Length is >= MinimumLength and <= MaximumLength
            && password.Distinct().Count() > 3
            && !CommonPasswords.Value.Contains(password)
            && !password.Equals(email, StringComparison.OrdinalIgnoreCase)
            && !(local.Length >= 4 && password.StartsWith(local, StringComparison.OrdinalIgnoreCase) && password.Length < local.Length + 6);
    }

    private static HashSet<string> Load()
    {
        using var stream = typeof(PasswordPolicy).Assembly.GetManifestResourceStream("common-passwords.txt")
            ?? throw new InvalidOperationException("Ressource common-passwords.txt absente.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
