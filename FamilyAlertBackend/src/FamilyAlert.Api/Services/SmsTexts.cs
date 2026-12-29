namespace FamilyAlert.Api.Services;

/// <summary>Textes des SMS. Courts, et sans rien dire de la personne recherchée : un téléphone se lit par-dessus l'épaule.</summary>
public static class SmsTexts
{
    public static string Code(string code) => $"FamilyAlert : votre code est {code}. Valable 10 minutes. Ne le donnez à personne.";

    public static string Confirmed(string reference, string link)
        => $"FamilyAlert : demande {reference} enregistrée. Un établissement vous appellera si une piste est sérieuse. Suivi : {link}";

    public static string EndingSoon(string reference, string link)
        => $"FamilyAlert : la demande {reference} s'arrête dans quelques jours. Complétez-la ici : {link}";

    public static string Exhausted(string reference, string link)
        => $"FamilyAlert : les recherches de la demande {reference} sont terminées. Pour les relancer une fois : {link}";

    public static string Disabled(string reference) => $"FamilyAlert : la demande {reference} n'est plus active.";
}
