import { SEX_LABELS } from '../../shared/person';
import { ageOf, dayOf, placeOf, SearchedPerson, SITUATION_LABELS } from '../../shared/searches';
import { Tone } from '../../shared/tone';
import { FAMILY_LABELS } from './case-types';
import { ageText } from './cases';
import { CaseSummary, Relationship } from './feedbacks';

export type MatchStatus = 'proposed' | 'plausible' | 'confirmed' | 'dismissed' | 'expired';
export type MatchResult = 'match' | 'partial' | 'different';
export type MatchCriterionKind =
  'sex' | 'situation' | 'full_name' | 'nickname' | 'age' | 'origin' | 'timing' | 'place' | 'signs';

export interface MatchListItem {
  id: string;
  case: CaseSummary;
  search_reference: string;
  score: number;
  status: MatchStatus;
  created_at: string;
}

export interface MatchToDo {
  total: number;
  matches: MatchListItem[];
}

export interface MatchDetail extends MatchListItem {
  compared: {
    origin: string | null;
    admission_date: string | null;
    death_or_deposit_date: string | null;
    descriptive_signs: string | null;
    city: string;
  };
  relationship: Relationship | null;
  /** Vide si la piste a expiré ou est écartée. */
  person: SearchedPerson | null;
  criteria: { kind: MatchCriterionKind; result: MatchResult; points: number; max_points: number }[];
  can_view_contact: boolean;
  decided_by: string | null;
  decided_at: string | null;
  comment: string | null;
}

export interface ComparisonRow {
  label: string;
  searched: string | null;
  known: string | null;
  /** Vide : une des deux informations manque. */
  result: MatchResult | null;
}

export const MATCH_STATUS_LABELS: Record<MatchStatus, string> = {
  proposed: 'À examiner',
  plausible: 'Plausible',
  confirmed: 'Confirmée',
  dismissed: 'Écartée',
  expired: 'Expirée',
};

export const MATCH_STATUS_TONES: Record<MatchStatus, Tone> = {
  proposed: 'coral',
  plausible: 'amber',
  confirmed: 'teal',
  dismissed: 'neutral',
  expired: 'neutral',
};

export const RESULT_LABELS: Record<MatchResult, string> = {
  match: 'Concorde',
  partial: 'Proche',
  different: 'Différent',
};

export const RESULT_TONES: Record<MatchResult, Tone> = {
  match: 'teal',
  partial: 'amber',
  different: 'coral',
};

/** La personne recherchée et celle du dossier, information par information. */
export function compare(match: MatchDetail, person: SearchedPerson): ComparisonRow[] {
  const { case: known, compared } = match;
  const arrival = compared.admission_date ?? compared.death_or_deposit_date;
  const rows: [MatchCriterionKind, string, string | null, string | null][] = [
    ['full_name', 'Nom', person.full_name, known.full_name],
    ['nickname', 'Surnom', person.nickname, known.nickname],
    ['sex', 'Sexe', person.sex && SEX_LABELS[person.sex], known.sex && SEX_LABELS[known.sex]],
    ['age', 'Âge', person.age === null ? null : ageOf(person.age), ageText(known)],
    ['origin', 'Origine', person.origin, compared.origin],
    [
      'timing',
      'Date',
      person.last_news_date && `Dernières nouvelles le ${dayOf(person.last_news_date)}`,
      arrival && `Arrivée le ${dayOf(arrival)}`,
    ],
    ['place', 'Lieu', placeOf(person), compared.city],
    ['signs', 'Signes', person.descriptive_signs, compared.descriptive_signs],
    [
      'situation',
      'Situation',
      person.situation === 'unknown' ? null : SITUATION_LABELS[person.situation],
      FAMILY_LABELS[known.family],
    ],
  ];
  return rows
    .filter(([, , searched, value]) => searched !== null || value !== null)
    .map(([kind, label, searched, value]) => ({
      label,
      searched,
      known: value,
      result: match.criteria.find((c) => c.kind === kind)?.result ?? null,
    }));
}
