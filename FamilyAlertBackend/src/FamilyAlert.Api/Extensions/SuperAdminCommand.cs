using System.Globalization;
using System.Net.Mail;
using System.Text;
using FamilyAlert.Api.Services;
using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Extensions;

/// <summary>
/// Gestion des superadmins depuis le serveur, sans e-mail : <c>dotnet FamilyAlert.Api.dll superadmin …</c>, lancé par
/// deploy/superadmin.sh. Qui peut lancer cette commande a déjà accès à la base et aux secrets.
/// </summary>
public static class SuperAdminCommand
{
    private const string Name = "superadmin";

    private const string Usage = """
        Gérer les superadmins de FamilyAlert :

          creer <e-mail>        crée le compte, ou lui donne un nouveau mot de passe
          liste                 affiche les comptes
          desactiver <e-mail>   ferme le compte et ses sessions
        """;

    public static bool IsRequested(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return args is [Name, ..];
    }

    /// <summary>Renvoie le code de sortie : 0 si la demande est faite.</summary>
    public static async Task<int> RunSuperAdminCommandAsync(this WebApplication app, string[] args)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(args);

        // Le mot de passe n'est jamais un argument : il resterait dans l'historique du terminal.
        Func<IServiceProvider, Task<string?>>? run = args[1..] switch
        {
            ["creer", var email] => s => SetPasswordAsync(s, email),
            ["liste"] => ListAsync,
            ["desactiver", var email] => s => DisableAsync(s, email),
            _ => null,
        };
        if (run is null)
        {
            await Console.Error.WriteLineAsync(Usage);
            return 1;
        }

        await app.MigrateDatabaseAsync();
        await using var scope = app.Services.CreateAsyncScope();
        if (await run(scope.ServiceProvider) is not { } error)
        {
            return 0;
        }

        await Console.Error.WriteLineAsync(error);
        return 1;
    }

    private static async Task<string?> SetPasswordAsync(IServiceProvider services, string email)
    {
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
        {
            return "Cette adresse e-mail n'est pas valide.";
        }

        var password = ReadPassword($"Mot de passe ({PasswordPolicy.MinimumLength} caractères au minimum) : ");
        if (password != ReadPassword("Le même, une seconde fois : "))
        {
            return "Les deux mots de passe sont différents. Rien n'a changé.";
        }

        var change = await services.GetRequiredService<ISuperAdminService>().SetPasswordAsync(email, password, CancellationToken.None);
        if (change != SuperAdminChange.Done)
        {
            return Explain(change);
        }

        var site = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<SiteOptions>>().Value.BaseUrl.TrimEnd('/');
        await Console.Out.WriteLineAsync(
            $"""
            Compte prêt : {AccountService.Normalize(email)}
            Connectez-vous dans les {AccountTokenService.ConsolePassLifetime.TotalMinutes:0} minutes sur {site}/connexion : aucun code ne sera demandé.
            """);
        return null;
    }

    private static async Task<string?> ListAsync(IServiceProvider services)
    {
        var accounts = await services.GetRequiredService<ISuperAdminService>().ListAsync(CancellationToken.None);
        if (accounts.Count == 0)
        {
            await Console.Out.WriteLineAsync("Aucun superadmin.");
        }

        foreach (var account in accounts)
        {
            var state = account.IsDisabled ? "désactivé" : account.IsActivated ? "actif" : "jamais activé";
            var seen = account.LastSignInAt is { } last
                ? $"dernière connexion le {last.UtcDateTime.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)} UTC"
                : "jamais connecté";
            await Console.Out.WriteLineAsync($"{account.Email}  {state}, {seen}");
        }

        return null;
    }

    private static async Task<string?> DisableAsync(IServiceProvider services, string email)
    {
        var change = await services.GetRequiredService<ISuperAdminService>().DisableAsync(email, CancellationToken.None);
        if (change != SuperAdminChange.Done)
        {
            return Explain(change);
        }

        await Console.Out.WriteLineAsync("Compte désactivé, sessions fermées. « creer » avec la même adresse le rouvre.");
        return null;
    }

    private static string Explain(SuperAdminChange change) => change switch
    {
        SuperAdminChange.UsedByEstablishment => "Cette adresse est déjà celle d'un compte d'établissement. Utilisez-en une autre.",
        SuperAdminChange.WeakPassword =>
            $"Mot de passe refusé : {PasswordPolicy.MinimumLength} caractères au minimum, ni courant, ni tiré de l'adresse. Rien n'a changé.",
        SuperAdminChange.NotFound => "Aucun superadmin n'a cette adresse. « liste » affiche les comptes.",
        SuperAdminChange.LastActive => "C'est le seul superadmin actif : créez-en un autre avant de le désactiver.",
        _ => "Le compte vient d'être modifié ailleurs. Recommencez.",
    };

    /// <summary>Saisie invisible ; une ligne simple si l'entrée ne vient pas d'un clavier.</summary>
    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            var line = Console.ReadLine() ?? string.Empty;
            Console.WriteLine();
            return line;
        }

        var typed = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                typed.Length = Math.Max(0, typed.Length - 1);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                typed.Append(key.KeyChar);
            }
        }

        Console.WriteLine();
        return typed.ToString();
    }
}
