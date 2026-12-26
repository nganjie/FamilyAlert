import { ApiError } from './api-error';

const MESSAGES: Record<string, string> = {
  network: 'Le service ne répond pas. Vérifiez votre connexion, puis réessayez.',
  'request.invalid': 'Certaines informations ne sont pas valables. Vérifiez le formulaire.',
  'data.concurrent_update':
    "Ces informations viennent d'être modifiées par quelqu'un d'autre. Rechargez la page, puis recommencez.",
  'auth.unauthenticated': 'Votre session est terminée. Reconnectez-vous.',
  'auth.forbidden': "Vous n'avez pas accès à cette action. Demandez à votre administrateur.",
  'auth.invalid_credentials':
    'E-mail ou mot de passe incorrect. Après 5 essais, attendez 15 minutes avant de recommencer.',
  'auth.account_disabled': 'Ce compte est désactivé. Adressez-vous à votre administrateur.',
  'auth.establishment_suspended':
    "L'accès de votre établissement est suspendu. Adressez-vous à l'équipe FamilyAlert.",
  'auth.code_invalid':
    'Ce code est faux ou a expiré. Après 5 essais, il faut en demander un nouveau.',
  'auth.code_not_sent': "Le code n'a pas pu être envoyé. Réessayez dans quelques minutes.",
  'auth.too_many_requests': "Trop d'essais. Attendez un moment, puis recommencez.",
  'account.link_invalid': 'Ce lien a expiré ou a déjà servi.',
  'account.weak_password':
    "Ce mot de passe est trop facile à deviner. Choisissez une phrase d'au moins 10 caractères.",
  'account.wrong_password': 'Le mot de passe actuel est incorrect.',
  'account.email_unavailable': 'Cette adresse e-mail est déjà utilisée par un autre compte.',
  'account.email_locked':
    "Le compte est déjà activé : son adresse e-mail ne peut plus être changée d'ici.",
  'account.already_activated': 'Ce compte est déjà activé.',
  'establishment.not_found': "Cet établissement n'existe pas.",
  'establishment.already_decided':
    'Une décision a déjà été prise sur cet établissement. Rechargez la page.',
  'user.not_found': "Cet utilisateur n'existe pas.",
  'user.last_administrator':
    "C'est le dernier administrateur de l'établissement. Donnez d'abord ce rôle à une autre personne.",
  'user.cannot_disable_self': 'Vous ne pouvez pas désactiver votre propre compte.',
  'user.role_required': 'Choisissez au moins un rôle.',
  'role.not_found': "Ce rôle n'existe plus. Rechargez la page.",
  'role.inactive': 'Un rôle désactivé ne peut pas être donné.',
  'role.name_taken': 'Un autre rôle porte déjà ce nom.',
  'case.not_found': "Ce dossier n'existe pas.",
  'case.locked': "L'avis est en attente ou approuvé : la fiche ne peut plus changer.",
  'case.type_locked': 'Un avis a déjà été envoyé : le type ne peut plus changer.',
  'case.not_ready': "L'avis n'est pas prêt. Corrigez les points signalés.",
  'case.not_pending': "Une décision vient d'être prise sur cet avis. Rechargez la page.",
  'case.already_decided': "Cet avis vient d'être traité par quelqu'un d'autre.",
  'case.own_release': 'Vous avez envoyé cet avis : une autre personne doit le valider.',
  'case.comment_required': 'Expliquez votre choix dans le commentaire.',
  'case.not_approved': "Cet avis n'est pas approuvé, ou vient d'être repris.",
  'case.already_published': "Cet avis vient d'être publié par quelqu'un d'autre.",
  'case.not_online': "Cet avis n'est plus en ligne.",
  'case.unchanged': "Cet avis est déjà en ligne, mot pour mot. Il n'y a rien à envoyer.",
  'case.not_active': 'Ce dossier est suspendu ou clôturé. Rechargez la page.',
  'case.stage_changed': "Quelqu'un d'autre vient de changer l'état de ce dossier.",
  'feedback.not_found': "Cette information n'existe pas.",
  'search.not_found': "Cette demande n'existe pas ou n'est plus accessible.",
  'search.not_available': 'Les demandes de recherche ne sont pas ouvertes pour le moment.',
  'search.consent_required': 'Votre accord est nécessaire pour lancer la recherche.',
  'search.too_vague': "Donnez au moins un nom, un surnom, ou l'âge avec un lieu.",
  'search.code_invalid': 'Ce code est faux ou périmé. Vérifiez-le, ou demandez-en un nouveau.',
  'search.code_not_sent': "Le SMS n'est pas parti. Vérifiez le numéro, puis réessayez.",
  'search.too_many_codes': "Trop de codes demandés aujourd'hui pour ce numéro. Réessayez demain.",
  'search.too_many':
    'Ce numéro a déjà 3 demandes en cours. Terminez-en une avant une nouvelle demande.',
  'search.session_expired': 'Votre accès a expiré. Demandez un nouveau code.',
  'search.closed': 'Cette demande est terminée.',
  'search.comment_required': 'Précisez le motif.',
  'match.not_found': "Cette piste n'existe pas.",
  'match.already_decided': "Quelqu'un vient de décider pour cette piste ou cette demande.",
  'match.expired': 'Cette piste a expiré : la demande est terminée ou le dossier est clôturé.',
  'match.contact_hidden': "Jugez d'abord la piste plausible pour voir les coordonnées.",
  'feedback.consent_required': 'Votre accord est nécessaire pour vous rappeler.',
  'release.not_online': "Cet avis n'est plus en cours. Appelez l'établissement.",
  'release.not_found': "Cette adresse ne correspond à aucun avis. Vérifiez qu'elle est complète.",
  'publication.not_found': "Cette diffusion n'existe plus. Rechargez la page.",
  'publication.not_removable': "L'avis est toujours en ligne : il n'y a rien à retirer.",
  'publication.not_failed': "Cet envoi n'est plus en échec.",
  'media_contact.not_found': "Ce média n'existe plus. Rechargez la page.",
  'media_contact.email_taken': 'Un autre média utilise déjà cette adresse e-mail.',
  'media_contact.too_many': 'Vous avez atteint la limite de 50 médias.',
  'case_type.not_found': "Ce type de cas n'existe pas.",
  'case_type.name_taken': 'Un autre type de cas porte déjà ce nom.',
  'case_type.field_not_allowed': 'Une information choisie ne convient pas à ce type de cas.',
  'case_type.required_fields_invalid': 'Rendez au moins une information obligatoire.',
  'case_type.template_invalid':
    "Le texte de l'avis contient une erreur. Corrigez-la, puis enregistrez.",
};

/** Texte à afficher : ce qui s'est passé, et quoi faire. */
export function messageOf(error: unknown): string {
  return (
    MESSAGES[ApiError.from(error).code] ??
    "Une erreur s'est produite. Réessayez dans quelques instants."
  );
}
