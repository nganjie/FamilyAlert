using FamilyAlert.Api.Services.Interfaces;

namespace FamilyAlert.Api.Services;

/// <summary>Textes des e-mails de compte. Aucun ne contient de donnée de patient (RG-14).</summary>
public static class EmailTemplates
{
    private const string Signature = "\n\nFamilyAlert\nCe message est automatique, merci de ne pas y répondre.";

    public static EmailMessage Activation(string to, string link) => new(
        to,
        "Activez votre compte FamilyAlert",
        $"Bonjour,\n\nUn compte FamilyAlert a été créé pour vous. Ouvrez ce lien pour choisir votre mot de passe :\n\n{link}\n\n"
        + "Le lien est valable 72 heures et ne sert qu'une fois. Ne le transmettez à personne." + Signature);

    public static EmailMessage PasswordReset(string to, string link) => new(
        to,
        "Choisissez un nouveau mot de passe",
        $"Bonjour,\n\nOuvrez ce lien pour choisir un nouveau mot de passe :\n\n{link}\n\n"
        + "Le lien est valable une heure. Si vous n'avez rien demandé, ignorez ce message : votre mot de passe ne change pas." + Signature);

    public static EmailMessage DeviceCode(string to, string code) => new(
        to,
        "Votre code de connexion",
        $"Bonjour,\n\nVotre code de connexion est : {code}\n\n"
        + "Il est valable 10 minutes. Si vous n'essayez pas de vous connecter, changez votre mot de passe : quelqu'un le connaît." + Signature);

    public static EmailMessage RequestRejected(string to, string establishment, string reason) => new(
        to,
        "Votre demande d'inscription",
        $"Bonjour,\n\nLa demande d'inscription de « {establishment} » n'a pas été acceptée.\n\nMotif : {reason}\n\n"
        + "Vous pouvez faire une nouvelle demande. Vos coordonnées ont été effacées." + Signature);
}
