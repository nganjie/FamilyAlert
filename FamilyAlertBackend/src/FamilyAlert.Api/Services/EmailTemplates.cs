using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Models;

namespace FamilyAlert.Api.Services;

/// <summary>Textes des e-mails. Aucun ne contient de donnée de patient (RG-14).</summary>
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

    public static EmailMessage ReleaseToApprove(string to, string caseType, string reference, string link, bool isReminder) => new(
        to,
        isReminder ? $"Rappel : avis à valider — {reference}" : $"Avis à valider — {reference}",
        (isReminder ? "Bonjour,\n\nUn avis attend toujours une décision.\n\n" : "Bonjour,\n\nUn avis attend votre décision.\n\n")
        + Subject(caseType, reference) + $"\n\nLire et décider :\n{link}" + Signature);

    public static EmailMessage ReleaseApproved(string to, string caseType, string reference, string link) => new(
        to,
        $"Avis approuvé — {reference}",
        $"Bonjour,\n\nL'avis est approuvé.\n\n{Subject(caseType, reference)}\n\nVoir le dossier :\n{link}" + Signature);

    /// <summary>Le commentaire du validateur reste dans l'application : il peut citer une personne.</summary>
    public static EmailMessage ReleaseReturned(string to, string caseType, string reference, string link, CorrectionReason reason) => new(
        to,
        $"Avis à corriger — {reference}",
        $"Bonjour,\n\nL'avis doit être corrigé avant d'être validé.\n\n{Subject(caseType, reference)}\nMotif : {ReasonText(reason)}\n\n"
        + $"Voir le dossier :\n{link}" + Signature);

    /// <summary>Le message du visiteur reste dans l'application : il parle d'une personne.</summary>
    public static EmailMessage FeedbackReceived(string to, string caseType, string reference, string link) => new(
        to,
        $"Information reçue — {reference}",
        $"Bonjour,\n\nUn visiteur a transmis une information au sujet d'un avis.\n\n{Subject(caseType, reference)}\n\n"
        + $"Lire et traiter :\n{link}" + Signature);

    /// <summary>La personne recherchée et le demandeur restent dans l'application.</summary>
    public static EmailMessage MatchProposed(string to, string caseType, string reference, string link, int score) => new(
        to,
        $"Piste à examiner — {reference}",
        $"Bonjour,\n\nUne demande de recherche ressemble à un de vos dossiers.\n\n{Subject(caseType, reference)}\nRessemblance : {score} sur 100\n\n"
        + $"Une piste n'est pas une identification. Comparer et décider :\n{link}" + Signature);

    public static EmailMessage RequestRejected(string to, string establishment, string reason) => new(
        to,
        "Votre demande d'inscription",
        $"Bonjour,\n\nLa demande d'inscription de « {establishment} » n'a pas été acceptée.\n\nMotif : {reason}\n\n"
        + "Vous pouvez faire une nouvelle demande. Vos coordonnées ont été effacées." + Signature);

    private static string Subject(string caseType, string reference) => $"Type de cas : {caseType}\nRéférence : {reference}";

    private static string ReasonText(CorrectionReason reason) => reason switch
    {
        CorrectionReason.MissingInformation => "information manquante",
        CorrectionReason.Wording => "formulation",
        CorrectionReason.DataToRemove => "donnée à retirer",
        _ => "voir le commentaire dans le dossier",
    };
}
