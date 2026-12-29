import { Permission } from '../../core/auth/models';
import { ESTABLISHMENT_TYPES, REGIONS } from '../../shared/establishment-labels';
import { IconName } from '../../shared/icons';
import { Tone } from '../../shared/tone';
import { REASON_LABELS } from './case-types';
import { CORRECTION_REASONS, EVENT_LABELS, WITHDRAWAL_REASONS } from './cases';
import { CHANNEL_LABELS, FEEDBACK_STATUS_LABELS } from './feedbacks';
import { MATCH_STATUS_LABELS } from './matches';
import { PERMISSION_LABELS } from './permission-labels';

export type JournalTopic =
  | 'access'
  | 'caller_contacts'
  | 'releases'
  | 'cases'
  | 'feedback'
  | 'channels'
  | 'rights'
  | 'settings';

export interface JournalChange {
  field: string;
  /** La valeur a changé, sans être gardée dans le journal. */
  is_masked: boolean;
  old_value: string | null;
  new_value: string | null;
}

export interface JournalEntry {
  id: string;
  at: string;
  actor_type: 'user' | 'super_admin' | 'public' | 'system';
  actor_id: string | null;
  actor: string | null;
  entity_type: string;
  action:
    | 'created'
    | 'updated'
    | 'deleted'
    | 'signed_in'
    | 'sign_in_failed'
    | 'signed_out'
    | 'password_changed'
    | 'contact_viewed';
  case_id: string | null;
  reference: string | null;
  subject: string | null;
  role: string | null;
  changes: JournalChange[];
}

export interface JournalPage {
  entries: JournalEntry[];
  has_more: boolean;
  actors: { id: string; name: string }[];
}

export interface JournalLine {
  title: string;
  /** Valeurs avant et après. */
  details: string[];
}

/** Une action de quelqu'un : tout ce qu'elle a changé d'un coup. */
export interface JournalAction {
  id: string;
  at: string;
  actor: string;
  case_id: string | null;
  reference: string | null;
  icon: IconName;
  tone: Tone;
  lines: JournalLine[];
}

export const TOPICS: { value: JournalTopic | ''; label: string }[] = [
  { value: '', label: 'Tout' },
  { value: 'releases', label: 'Avis' },
  { value: 'cases', label: 'Dossiers' },
  { value: 'feedback', label: 'Informations reçues' },
  { value: 'caller_contacts', label: 'Coordonnées consultées' },
  { value: 'channels', label: 'Diffusion' },
  { value: 'access', label: 'Connexions' },
  { value: 'rights', label: 'Personnes et rôles' },
  { value: 'settings', label: 'Réglages' },
];

const LOOKS: Record<string, { icon: IconName; tone: Tone }> = {
  establishment: { icon: 'hospital', tone: 'amber' },
  case_event: { icon: 'folder-open', tone: 'sky' },
  release_version: { icon: 'globe', tone: 'teal' },
  case: { icon: 'folder-open', tone: 'sky' },
  feedback: { icon: 'phone', tone: 'coral' },
  match_proposal: { icon: 'search', tone: 'amber' },
  publication: { icon: 'radio', tone: 'sky' },
  user: { icon: 'users-round', tone: 'teal' },
  user_role: { icon: 'shield-check', tone: 'teal' },
  role: { icon: 'shield-check', tone: 'teal' },
  account: { icon: 'user-round', tone: 'neutral' },
  case_type: { icon: 'clipboard-list', tone: 'amber' },
  media_contact: { icon: 'mail', tone: 'amber' },
};

/** La première entité d'une action donne son icône et sa première ligne. */
const ORDER = Object.keys(LOOKS);

const FIELD_NAMES: Record<string, string> = {
  name: 'Nom',
  type: 'Type',
  region: 'Région',
  city: 'Ville',
  address: 'Adresse',
  phone: 'Téléphone',
  email: 'E-mail',
  allows_self_approval: 'Valider ses propres avis',
  quiet_days: 'Jours avant de signaler un avis sans nouvelle',
  media_message: 'Message aux médias',
};

/** Le journal garde les valeurs telles que le serveur les nomme : « NoFollowUp ». */
const key = (value: string) => value.replace(/(?<=[a-z0-9])(?=[A-Z])/g, '_').toLowerCase();

const translate = (labels: Record<string, string>, value: string | null | undefined) =>
  value ? (labels[key(value)] ?? value) : '';

const listOf = (value: string | null) => (value ? value.split(', ') : []);

function readable(field: string, value: string | null): string {
  switch (field) {
    case 'type':
      return translate(ESTABLISHMENT_TYPES, value);
    case 'region':
      return translate(REGIONS, value);
    case 'allows_self_approval':
      return value === 'True' ? 'oui' : 'non';
    default:
      return value || 'vide';
  }
}

function permissionDetails(change: JournalChange): string[] {
  const before = listOf(change.old_value);
  const after = listOf(change.new_value);
  const names = (list: string[]) =>
    list.map((p) => PERMISSION_LABELS[key(p) as Permission] ?? p).join(', ');
  const added = after.filter((p) => !before.includes(p));
  const removed = before.filter((p) => !after.includes(p));
  return [
    ...(added.length > 0 ? [`Ajouté : ${names(added)}`] : []),
    ...(removed.length > 0 ? [`Retiré : ${names(removed)}`] : []),
  ];
}

/** Phrase d'une ligne du journal ; vide si elle n'apprend rien (compteur, conséquence d'une autre ligne). */
export function lineOf(entry: JournalEntry): JournalLine | null {
  const { action } = entry;
  // « Mot de passe changé » suffit quand la personne agit pour elle-même.
  const subject = entry.subject === entry.actor ? null : entry.subject;
  const change = (field: string) => entry.changes.find((c) => c.field === field);
  const value = (field: string) => change(field)?.new_value;
  const named = (text: string) => (subject ? `${text} : ${subject}` : text);
  const line = (title: string, details: string[] = []) => ({ title, details });
  const isNew = action === 'created';
  const isGone = action === 'deleted';

  switch (entry.entity_type) {
    case 'account':
      switch (action) {
        case 'signed_in':
          return line('Connexion');
        case 'sign_in_failed':
          return line(named('Connexion refusée'));
        case 'signed_out':
          return line('Déconnexion');
        case 'password_changed':
          return line(named('Mot de passe changé'));
        case 'created':
          return null;
      }

      if (change('disabled_at')) {
        return line(named(value('disabled_at') ? 'Compte désactivé' : 'Compte réactivé'));
      }

      return change('activated_at')
        ? line(named('Compte activé'))
        : change('email')
          ? line(named('Adresse de connexion modifiée'))
          : null;
    case 'user':
      return line(named(isNew ? 'Personne ajoutée' : 'Coordonnées modifiées'));
    case 'user_role':
      return line(
        `Rôle ${entry.role ? `« ${entry.role} » ` : ''}${isNew ? 'donné' : 'retiré'}${subject ? ` à ${subject}` : ''}`,
      );
    case 'role': {
      const permissions = change('permissions');
      return isNew || isGone
        ? line(named(isNew ? 'Rôle créé' : 'Rôle supprimé'))
        : line(
            named(
              value('is_active') === 'False'
                ? 'Rôle désactivé'
                : value('is_active') === 'True'
                  ? 'Rôle réactivé'
                  : 'Rôle modifié',
            ),
            permissions ? permissionDetails(permissions) : [],
          );
    }

    case 'establishment': {
      const status = value('status');
      if (isNew || status) {
        return line(
          isNew
            ? "Demande d'inscription envoyée"
            : status === 'Suspended'
              ? 'Établissement suspendu'
              : status === 'Rejected'
                ? 'Inscription refusée'
                : 'Établissement activé',
        );
      }

      const known = entry.changes.filter((c) => c.field in FIELD_NAMES);
      return known.length === 0
        ? null
        : line(
            "Réglages de l'établissement modifiés",
            known.map((c) =>
              c.field === 'media_message'
                ? FIELD_NAMES[c.field]
                : `${FIELD_NAMES[c.field]} : ${readable(c.field, c.old_value)} → ${readable(c.field, c.new_value)}`,
            ),
          );
    }

    case 'case_type':
      return line(
        named(
          isNew
            ? 'Type de cas ajouté'
            : value('is_active') === 'True'
              ? 'Type de cas activé'
              : value('is_active') === 'False'
                ? 'Type de cas désactivé'
                : 'Type de cas modifié',
        ),
      );
    case 'media_contact':
      return line(named(isNew ? 'Média ajouté' : isGone ? 'Média supprimé' : 'Média modifié'), []);
    case 'case':
      return isNew
        ? line('Dossier ouvert')
        : change('checked_at')
          ? line("Avis toujours d'actualité")
          : entry.changes.every((c) => ['stage', 'version_count', 'public_code'].includes(c.field))
            ? null
            : line('Fiche modifiée');
    case 'case_event': {
      const reason = value('closure_reason');
      const title = translate(EVENT_LABELS, value('kind'));
      return line(reason ? `${title} : ${translate(REASON_LABELS, reason)}` : title);
    }

    case 'release_version': {
      const reason = value('correction_reason') ?? value('withdrawal_reason');
      const suffix = reason
        ? ` : ${translate({ ...CORRECTION_REASONS, ...WITHDRAWAL_REASONS }, reason)}`
        : '';
      if (isNew) {
        return line(`Avis n° ${value('number')} envoyé pour validation`);
      }

      switch (value('status')) {
        case 'Approved':
          return line(
            value('is_self_approved') === 'True'
              ? "Avis approuvé par la personne qui l'a envoyé"
              : 'Avis approuvé',
          );
        case 'NeedsCorrection':
          return line(`Avis à corriger${suffix}`);
        case 'Published':
          return line('Avis publié');
        case 'Withdrawn':
          return line(`Avis retiré${suffix}`);
        case 'Recalled':
          return line('Avis repris pour modification');
        default:
          return null;
      }
    }

    case 'feedback':
      if (action === 'contact_viewed') {
        return line('Coordonnées de la personne qui a appelé consultées');
      }

      return isNew
        ? line(`Information reçue : ${translate(CHANNEL_LABELS, value('channel'))}`)
        : value('status')
          ? line(`Information classée : ${translate(FEEDBACK_STATUS_LABELS, value('status'))}`)
          : line("Suivi d'une information modifié");
    case 'match_proposal':
      if (action === 'contact_viewed') {
        return line("Coordonnées de l'auteur d'une demande de recherche consultées");
      }

      return isNew
        ? line('Piste proposée')
        : value('status')
          ? line(`Piste classée : ${translate(MATCH_STATUS_LABELS, value('status'))}`)
          : null;
    case 'publication': {
      const removal = value('removal_state');
      const state = value('state');
      if (removal) {
        return line(
          named(
            removal === 'Done'
              ? 'Retrait noté'
              : removal === 'Failed'
                ? 'Consigne de retrait non envoyée'
                : 'Consigne de retrait demandée',
          ),
        );
      }

      if (isNew) {
        const channel = value('channel');
        return line(
          channel === 'Poster'
            ? 'Affiche posée'
            : channel === 'Whatsapp'
              ? 'Avis partagé sur WhatsApp'
              : named('Envoi demandé'),
        );
      }

      return state === 'Done'
        ? line(named('Avis envoyé'))
        : state === 'Failed'
          ? line(named('Avis non envoyé'))
          : state === 'Pending'
            ? line(named('Nouvel envoi demandé'))
            : state === 'Cancelled'
              ? line(named('Envoi abandonné'))
              : null;
    }

    default:
      return null;
  }
}

function actorOf(entry: JournalEntry): string {
  switch (entry.actor_type) {
    case 'user':
      return entry.actor ?? 'Personne inconnue';
    case 'super_admin':
      return 'Équipe FamilyAlert';
    case 'public':
      return 'Visiteur du site';
    case 'system':
      return 'Automatique';
  }
}

/** Réunit les lignes d'une même personne au même instant : elles viennent d'une seule action. */
export function actionsOf(entries: JournalEntry[]): JournalAction[] {
  const groups: JournalEntry[][] = [];
  for (const entry of entries) {
    const last = groups.at(-1)?.[0];
    if (
      last?.at === entry.at &&
      last.actor_id === entry.actor_id &&
      last.actor_type === entry.actor_type
    ) {
      groups.at(-1)!.push(entry);
    } else {
      groups.push([entry]);
    }
  }

  return groups.flatMap((group) => {
    const told = group
      .map((entry) => ({ entry, line: lineOf(entry) }))
      .filter((t): t is { entry: JournalEntry; line: JournalLine } => t.line !== null)
      .sort((a, b) => ORDER.indexOf(a.entry.entity_type) - ORDER.indexOf(b.entry.entity_type));
    if (told.length === 0) {
      return [];
    }

    const { entry } = told[0];
    return [
      {
        id: group[0].id,
        at: entry.at,
        actor: actorOf(entry),
        case_id: entry.case_id,
        reference: entry.reference,
        ...LOOKS[entry.entity_type],
        lines: told.map((t) => t.line),
      },
    ];
  });
}

const DAY = new Intl.DateTimeFormat('fr', { dateStyle: 'full', timeZone: 'Africa/Douala' });

export function daysOf(actions: JournalAction[]): { day: string; actions: JournalAction[] }[] {
  const days: { day: string; actions: JournalAction[] }[] = [];
  for (const action of actions) {
    const day = DAY.format(new Date(action.at));
    if (days.at(-1)?.day === day) {
      days.at(-1)!.actions.push(action);
    } else {
      days.push({ day, actions: [action] });
    }
  }

  return days;
}
