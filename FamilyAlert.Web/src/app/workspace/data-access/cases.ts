import { formatDate } from '@angular/common';
import { NoticeContent } from '../../shared/components/notice';
import { Sex, SEX_LABELS } from '../../shared/person';
import { Tone } from '../../shared/tone';
import {
  CaseFamily,
  ClosureReason,
  DictionaryField,
  FIELD_LABELS,
  REASON_LABELS,
  ReleaseText,
} from './case-types';
import { FeedbackToDo } from './feedbacks';
import { MatchToDo } from './matches';

export type Circumstance =
  'road_accident' | 'illness_in_public' | 'found_in_public' | 'found_alone';
export type InformationSource = 'person' | 'document' | 'witness' | 'service';

export type ReleaseStatus =
  | 'draft'
  | 'pending_approval'
  | 'needs_correction'
  | 'approved'
  | 'published'
  | 'withdrawn'
  | 'recalled';

export type CaseStage = 'active' | 'suspended' | 'closed';

/** Suspension ou clôture d'un dossier, et leur retour en arrière. */
export interface CaseEvent {
  kind: 'closed' | 'reopened' | 'suspended' | 'resumed';
  at: string;
  by: string | null;
  reason: ClosureReason | null;
  comment: string | null;
}

export interface CaseCriteria {
  q?: string;
  status?: ReleaseStatus | '';
  stage?: CaseStage | '';
  offset?: number;
  limit?: number;
}

export interface PersonInfo {
  full_name: string | null;
  nickname: string | null;
  sex: Sex | null;
  age_from: number | null;
  age_to: number | null;
  is_age_estimated: boolean;
  birth_date: string | null;
  origin: string | null;
  admission_date: string | null;
  care_end_date: string | null;
  death_or_deposit_date: string | null;
  is_deposit: boolean;
  disposition_deadline: string | null;
  circumstance: Circumstance | null;
  descriptive_signs: string | null;
  companion_present: boolean | null;
  depositing_authority: string | null;
  origin_service: string | null;
  information_source: InformationSource | null;
  internal_notes: string | null;
}

export interface CaseSheetType {
  id: string;
  name: string;
  family: CaseFamily;
  fields: DictionaryField[];
  required_fields: DictionaryField[];
}

export type CaseProblemKind =
  | 'missing_field'
  | 'filler_value'
  | 'future_date'
  | 'invalid_age'
  | 'phone_number'
  | 'internal_value';

export interface CaseProblem {
  kind: CaseProblemKind;
  field: DictionaryField | null;
}

export type CorrectionReason = 'missing_information' | 'wording' | 'data_to_remove' | 'other';

export interface Decision {
  decided_at: string;
  decided_by: string | null;
  /** Vide pour une approbation. */
  reason: CorrectionReason | null;
  comment: string | null;
  is_self_approved: boolean;
}

export type WithdrawalReason =
  'replaced' | 'mistake' | 'requested' | 'no_longer_needed' | 'other' | 'case_closed';

export interface Publication {
  published_at: string;
  published_by: string | null;
  /** Vide tant que l'avis est en ligne. */
  withdrawn_at: string | null;
  withdrawn_by: string | null;
  reason: WithdrawalReason | null;
  comment: string | null;
}

export interface ReleaseVersion {
  number: number;
  status: ReleaseStatus;
  content: NoticeContent;
  fingerprint: string;
  is_text_adjusted: boolean;
  submitted_at: string;
  submitted_by: string | null;
  decision: Decision | null;
  /** Vide si la version n'a jamais été en ligne. */
  publication: Publication | null;
  ended_at: string | null;
  ended_by: string | null;
}

export interface CaseDetail {
  id: string;
  reference: string;
  status: ReleaseStatus;
  type: CaseSheetType;
  person: PersonInfo;
  preview: NoticeContent;
  problems: CaseProblem[];
  is_text_adjusted: boolean;
  is_text_outdated: boolean;
  can_decide: boolean;
  has_approver: boolean;
  public_code: string | null;
  online_version: number | null;
  /** L'avis composé par la fiche est exactement celui en ligne. */
  is_unchanged: boolean;
  stage: CaseStage;
  closure_reasons: ClosureReason[];
  /** Du plus récent au plus ancien. */
  events: CaseEvent[];
  versions: ReleaseVersion[];
  created_at: string;
  created_by: string | null;
  updated_at: string;
  version: number;
}

export type PersonSummary = Pick<
  PersonInfo,
  'full_name' | 'nickname' | 'sex' | 'age_from' | 'age_to' | 'is_age_estimated'
>;

export interface CaseListItem extends PersonSummary {
  id: string;
  reference: string;
  type_name: string;
  family: CaseFamily;
  status: ReleaseStatus;
  is_online: boolean;
  stage: CaseStage;
  pending_feedbacks: number;
  updated_at: string;
}

export interface ToDoList {
  total: number;
  cases: CaseListItem[];
}

/** Ce qui attend la personne connectée. */
export interface ToDo {
  to_approve: ToDoList;
  to_correct: ToDoList;
  to_publish: ToDoList;
  /** Envoi en échec, ou avis à retirer d'un endroit. */
  to_check: ToDoList;
  /** En ligne, sans retour ni action depuis longtemps. */
  quiet: ToDoList;
  feedback: FeedbackToDo;
  /** Demandes de recherche qui ressemblent à un dossier. */
  matches: MatchToDo;
}

export interface SaveCaseRequest {
  case_type_id: string;
  person: PersonInfo;
  text: ReleaseText | null;
  version: number;
  id?: string;
}

export const STATUS_LABELS: Record<ReleaseStatus, string> = {
  draft: 'Brouillon',
  pending_approval: 'En attente',
  needs_correction: 'À corriger',
  approved: 'À publier',
  published: 'En ligne',
  withdrawn: 'Retiré',
  recalled: 'Repris',
};

export const STATUS_TONES: Record<ReleaseStatus, Tone> = {
  draft: 'neutral',
  pending_approval: 'amber',
  needs_correction: 'coral',
  approved: 'sky',
  published: 'teal',
  withdrawn: 'neutral',
  recalled: 'neutral',
};

export const STAGE_LABELS: Record<Exclude<CaseStage, 'active'>, string> = {
  suspended: 'Suspendu',
  closed: 'Clôturé',
};

export const CORRECTION_REASONS: Record<CorrectionReason, string> = {
  missing_information: 'Information manquante',
  wording: 'Formulation à revoir',
  data_to_remove: 'Donnée à retirer',
  other: 'Autre',
};

export const WITHDRAWAL_REASONS: Record<WithdrawalReason, string> = {
  replaced: 'Remplacé par un avis plus récent',
  mistake: "Erreur dans l'avis",
  requested: 'Demande de la personne ou de sa famille',
  no_longer_needed: "L'avis n'est plus utile",
  other: 'Autre',
  case_closed: 'Dossier clôturé',
};

/** Un avis envoyé ou approuvé fige la fiche. */
export function isLocked(status: ReleaseStatus): boolean {
  return status === 'pending_approval' || status === 'approved';
}

export const CIRCUMSTANCE_LABELS: Record<Circumstance, string> = {
  road_accident: 'Accident de la circulation',
  illness_in_public: 'Malaise dans un lieu public',
  found_in_public: 'Trouvé dans un lieu public',
  found_alone: 'Trouvé seul',
};

/** Pour un décès, seulement où le corps a été trouvé : jamais la cause. */
export const CIRCUMSTANCES: Record<CaseFamily, Circumstance[]> = {
  living: ['road_accident', 'illness_in_public', 'found_in_public', 'found_alone'],
  deceased: ['found_in_public', 'found_alone'],
};

export const SOURCE_LABELS: Record<InformationSource, string> = {
  person: 'La personne elle-même',
  document: 'Un document',
  witness: 'Un témoin ou un accompagnant',
  service: 'Le service',
};

/** Informations que le public ne verra jamais. */
export const INTERNAL_FIELDS: ReadonlySet<DictionaryField> = new Set([
  'companion_present',
  'depositing_authority',
  'origin_service',
  'information_source',
  'internal_notes',
]);

const PROBLEM_TEXTS: Record<CaseProblemKind, string> = {
  missing_field: 'à remplir',
  filler_value: "laissez le champ vide si l'information est inconnue",
  future_date: 'cette date est dans le futur',
  invalid_age: 'la fin de la tranche doit dépasser le début',
  phone_number: "retirez le numéro, le téléphone de l'établissement est ajouté automatiquement",
  internal_value: "cette information interne figure dans le texte de l'avis",
};

export function problemText({ kind, field }: CaseProblem): string {
  const text = PROBLEM_TEXTS[kind];
  return `${field ? FIELD_LABELS[field] : "Texte de l'avis"} : ${text}.`;
}

export function ageText(person: PersonSummary): string | null {
  const { age_from: from, age_to: to, is_age_estimated: isEstimated } = person;
  if (from === null) {
    return null;
  }

  if (to !== null && to !== from) {
    return `${from} à ${to} ans`;
  }

  return `${isEstimated ? 'environ ' : ''}${from} ${from > 1 ? 'ans' : 'an'}`;
}

/** Nom de la personne ou, à défaut, ce qui la décrit. */
export function personName(person: PersonSummary): string {
  const { sex } = person;
  const age = ageText(person);
  const who = sex && sex !== 'undetermined' ? SEX_LABELS[sex] : 'Personne';
  return (
    person.full_name ??
    person.nickname ??
    (age ? `${who}, ${age}` : sex === 'male' ? 'Homme non identifié' : `${who} non identifiée`)
  );
}

const day = (date: string | null) => date && formatDate(date, 'd MMMM y', 'fr');

/** Valeur d'une information, prête à lire ; vide si elle n'est pas connue. */
export function fieldValue(person: PersonInfo, field: DictionaryField): string | null {
  switch (field) {
    case 'sex':
      return person.sex && SEX_LABELS[person.sex];
    case 'age':
      return ageText(person);
    case 'birth_date':
    case 'admission_date':
    case 'care_end_date':
    case 'disposition_deadline':
      return day(person[field]);
    case 'death_or_deposit_date': {
      const date = day(person.death_or_deposit_date);
      return date && `${person.is_deposit ? 'Dépôt' : 'Décès'} le ${date}`;
    }
    case 'circumstance':
      return person.circumstance && CIRCUMSTANCE_LABELS[person.circumstance];
    case 'companion_present':
      return person.companion_present === null ? null : person.companion_present ? 'Oui' : 'Non';
    case 'information_source':
      return person.information_source && SOURCE_LABELS[person.information_source];
    default:
      return person[field];
  }
}

export interface HistoryEntry {
  title: string;
  at: string;
  by: string | null;
  text?: string;
  hint?: string;
  /** Texte figé à l'envoi. */
  sent?: ReleaseVersion;
}

export const EVENT_LABELS: Record<CaseEvent['kind'], string> = {
  closed: 'Dossier clôturé',
  reopened: 'Dossier rouvert',
  suspended: 'Dossier suspendu',
  resumed: 'Dossier repris',
};

const withComment = (label: string, comment: string | null) =>
  comment ? `${label} : ${comment}` : label;

/** Tout ce qui est arrivé au dossier, du plus récent au plus ancien. */
export function historyOf(item: CaseDetail): HistoryEntry[] {
  const entries: HistoryEntry[] = item.events.map((event) => ({
    title: EVENT_LABELS[event.kind],
    at: event.at,
    by: event.by,
    text: event.reason
      ? withComment(REASON_LABELS[event.reason], event.comment)
      : (event.comment ?? undefined),
  }));
  for (const version of item.versions) {
    const name = `Avis n° ${version.number}`;
    const { publication, decision } = version;
    if (version.ended_at) {
      entries.push({ title: `${name} repris`, at: version.ended_at, by: version.ended_by });
    }

    if (publication?.withdrawn_at) {
      entries.push({
        title: `${name} retiré`,
        at: publication.withdrawn_at,
        by: publication.withdrawn_by,
        text: withComment(WITHDRAWAL_REASONS[publication.reason!], publication.comment),
      });
    }

    if (publication) {
      entries.push({
        title: `${name} publié`,
        at: publication.published_at,
        by: publication.published_by,
      });
    }

    if (decision) {
      entries.push({
        title: `${name} ${decision.reason ? 'à corriger' : 'approuvé'}`,
        at: decision.decided_at,
        by: decision.decided_by,
        hint: decision.is_self_approved ? "Validé par la personne qui l'a envoyé" : undefined,
        text: decision.reason
          ? withComment(CORRECTION_REASONS[decision.reason], decision.comment)
          : undefined,
      });
    }

    entries.push({
      title: `${name} envoyé pour validation`,
      at: version.submitted_at,
      by: version.submitted_by,
      sent: version,
    });
  }

  entries.push({ title: 'Dossier ouvert', at: item.created_at, by: item.created_by });
  return entries.sort((a, b) => Date.parse(b.at) - Date.parse(a.at));
}
