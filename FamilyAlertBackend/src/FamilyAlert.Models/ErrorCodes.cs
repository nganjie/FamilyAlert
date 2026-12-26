namespace FamilyAlert.Models;

public static class AuthErrorCodes
{
    public const string Unauthenticated = "auth.unauthenticated";
    public const string Forbidden = "auth.forbidden";
    public const string InvalidCredentials = "auth.invalid_credentials";
    public const string AccountDisabled = "auth.account_disabled";
    public const string EstablishmentSuspended = "auth.establishment_suspended";
    public const string CodeInvalid = "auth.code_invalid";
    public const string CodeNotSent = "auth.code_not_sent";
    public const string TooManyRequests = "auth.too_many_requests";
}

public static class AccountErrorCodes
{
    public const string LinkInvalid = "account.link_invalid";
    public const string WeakPassword = "account.weak_password";
    public const string WrongPassword = "account.wrong_password";
    public const string EmailUnavailable = "account.email_unavailable";
    public const string EmailLocked = "account.email_locked";
    public const string AlreadyActivated = "account.already_activated";
}

public static class EstablishmentErrorCodes
{
    public const string NotFound = "establishment.not_found";
    public const string AlreadyDecided = "establishment.already_decided";
}

public static class UserErrorCodes
{
    public const string NotFound = "user.not_found";
    public const string LastAdministrator = "user.last_administrator";
    public const string CannotDisableSelf = "user.cannot_disable_self";
    public const string RoleRequired = "user.role_required";
}

public static class RoleErrorCodes
{
    public const string NotFound = "role.not_found";
    public const string Inactive = "role.inactive";
    public const string NameTaken = "role.name_taken";
}

public static class CaseTypeErrorCodes
{
    public const string NotFound = "case_type.not_found";
    public const string NameTaken = "case_type.name_taken";
    public const string FieldNotAllowed = "case_type.field_not_allowed";
    public const string RequiredFieldsInvalid = "case_type.required_fields_invalid";
    public const string TemplateInvalid = "case_type.template_invalid";
}

public static class CaseErrorCodes
{
    public const string NotFound = "case.not_found";

    /// <summary>Un avis est en attente ou approuvé : la fiche ne change plus.</summary>
    public const string Locked = "case.locked";
    public const string TypeLocked = "case.type_locked";
    public const string NotReady = "case.not_ready";
    public const string NotPending = "case.not_pending";

    /// <summary>Un autre a décidé, ou l'avis a été repris.</summary>
    public const string AlreadyDecided = "case.already_decided";
    public const string OwnRelease = "case.own_release";
    public const string CommentRequired = "case.comment_required";

    /// <summary>L'avis a été repris, ou n'a jamais été approuvé.</summary>
    public const string NotApproved = "case.not_approved";
    public const string AlreadyPublished = "case.already_published";
    public const string NotOnline = "case.not_online";

    /// <summary>Le texte à envoyer est celui qui est déjà en ligne.</summary>
    public const string Unchanged = "case.unchanged";

    /// <summary>Le dossier est suspendu ou clôturé.</summary>
    public const string NotActive = "case.not_active";

    /// <summary>Un autre a déjà clôturé, suspendu ou repris le dossier.</summary>
    public const string StageChanged = "case.stage_changed";
}

public static class ReleaseErrorCodes
{
    public const string NotFound = "release.not_found";
    public const string NotOnline = "release.not_online";
}

public static class FeedbackErrorCodes
{
    public const string NotFound = "feedback.not_found";
    public const string ConsentRequired = "feedback.consent_required";
}

public static class PublicationErrorCodes
{
    public const string NotFound = "publication.not_found";

    /// <summary>L'avis est toujours en ligne.</summary>
    public const string NotRemovable = "publication.not_removable";
    public const string NotFailed = "publication.not_failed";
}

public static class MediaContactErrorCodes
{
    public const string NotFound = "media_contact.not_found";
    public const string EmailTaken = "media_contact.email_taken";
    public const string TooMany = "media_contact.too_many";
}
