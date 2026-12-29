import { Permission } from '../../core/auth/models';

/** Ce que chaque permission autorise, dans les mots du terrain. */
export const PERMISSION_LABELS: Record<Permission, string> = {
  read_cases: 'Voir les dossiers',
  view_caller_contacts: 'Voir les coordonnées des personnes qui appellent',
  edit_cases: 'Créer et modifier les dossiers',
  submit_releases: "Demander la validation d'un communiqué",
  approve_releases: 'Valider ou refuser un communiqué',
  publish_releases: 'Publier un communiqué',
  withdraw_publications: 'Retirer un communiqué publié',
  record_feedback: 'Noter les appels et informations reçus',
  review_matches: 'Examiner les pistes venues des demandes de recherche',
  close_cases: 'Clôturer un dossier',
  administer: "Gérer l'établissement, les utilisateurs et les rôles",
};
