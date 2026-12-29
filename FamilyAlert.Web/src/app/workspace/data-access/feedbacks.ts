import { IconName } from '../../shared/icons';
import { Tone } from '../../shared/tone';
import { PersonSummary } from './cases';
import { CaseFamily } from './case-types';

export type FeedbackChannel =
  'call' | 'message' | 'visit' | 'online_comment' | 'public_form' | 'match';
export type FeedbackStatus = 'new' | 'to_verify' | 'conclusive' | 'inconclusive';
export type FollowUp = 'call_back' | 'summon' | 'forward' | 'none';
export type Relationship = 'family' | 'friend' | 'neighbour' | 'colleague' | 'other';

export interface CaseSummary extends PersonSummary {
  id: string;
  reference: string;
  type_name: string;
  family: CaseFamily;
}

/** Information reçue au sujet d'un dossier. */
export interface Feedback {
  id: string;
  case: CaseSummary;
  channel: FeedbackChannel;
  relationship: Relationship | null;
  summary: string;
  follow_up: FollowUp | null;
  status: FeedbackStatus;
  note: string | null;
  has_contact: boolean;
  created_at: string;
  /** Vide pour le formulaire public. */
  created_by: string | null;
  updated_at: string;
  updated_by: string | null;
  /** Piste d'où vient l'information. */
  match_id: string | null;
  version: number;
}

export interface FeedbackToDo {
  total: number;
  feedbacks: Feedback[];
}

export interface CallerContact {
  name: string | null;
  phone: string | null;
}

export interface RecordFeedbackRequest {
  id: string;
  channel: FeedbackChannel;
  summary: string;
  follow_up: FollowUp;
  caller_name: string | null;
  caller_phone: string | null;
}

export interface HandleFeedbackRequest {
  follow_up: FollowUp;
  status: FeedbackStatus;
  note: string | null;
  version: number;
}

export function isPending(feedback: Feedback): boolean {
  return feedback.status === 'new' || feedback.status === 'to_verify';
}

export const CHANNEL_LABELS: Record<FeedbackChannel, string> = {
  call: 'Appel',
  message: 'Message',
  visit: 'Visite',
  online_comment: 'Commentaire en ligne',
  public_form: 'Site FamilyAlert',
  match: 'Demande de recherche',
};

export const CHANNEL_ICONS: Record<FeedbackChannel, IconName> = {
  call: 'phone',
  message: 'message-circle',
  visit: 'user-round',
  online_comment: 'share-2',
  public_form: 'globe',
  match: 'search',
};

export const FEEDBACK_STATUS_LABELS: Record<FeedbackStatus, string> = {
  new: 'Nouveau',
  to_verify: 'À vérifier',
  conclusive: 'Concluant',
  inconclusive: 'Non concluant',
};

export const FEEDBACK_STATUS_TONES: Record<FeedbackStatus, Tone> = {
  new: 'coral',
  to_verify: 'amber',
  conclusive: 'teal',
  inconclusive: 'neutral',
};

export const FOLLOW_UP_LABELS: Record<FollowUp, string> = {
  call_back: 'Rappeler la personne',
  summon: "Inviter la personne à l'établissement",
  forward: "Transmettre à l'équipe habilitée",
  none: 'Aucune suite',
};

export const RELATIONSHIP_LABELS: Record<Relationship, string> = {
  family: 'Famille',
  friend: 'Ami ou amie',
  neighbour: 'Voisin ou voisine',
  colleague: 'Collègue',
  other: 'Autre',
};
