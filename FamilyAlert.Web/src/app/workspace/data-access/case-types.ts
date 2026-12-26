import { Tone } from '../../shared/tone';

export type CaseFamily = 'living' | 'deceased';

export type DictionaryField =
  | 'full_name'
  | 'nickname'
  | 'sex'
  | 'age'
  | 'birth_date'
  | 'origin'
  | 'admission_date'
  | 'care_end_date'
  | 'death_or_deposit_date'
  | 'disposition_deadline'
  | 'circumstance'
  | 'descriptive_signs'
  | 'companion_present'
  | 'depositing_authority'
  | 'origin_service'
  | 'information_source'
  | 'internal_notes';

export type ClosureReason =
  | 'relatives_found'
  | 'identity_confirmed'
  | 'transferred'
  | 'body_returned'
  | 'dispositions_taken'
  | 'no_follow_up'
  | 'other';

export interface CaseTypeDto {
  id: string;
  name: string;
  family: CaseFamily;
  is_active: boolean;
  fields: DictionaryField[];
  required_fields: DictionaryField[];
  closure_reasons: ClosureReason[];
  title: string;
  body: string;
  default_title: string;
  default_body: string;
  version: number;
}

export interface CaseTypeListDto {
  case_types: CaseTypeDto[];
  missing_from_catalog: number;
}

export interface CaseDictionaryDto {
  fields: {
    field: DictionaryField;
    is_publishable: boolean;
    families: CaseFamily[];
    tokens: string[];
  }[];
  closure_reasons: { reason: ClosureReason; families: CaseFamily[] }[];
}

export type CaseTypeChanges = Omit<CaseTypeDto, 'id' | 'family' | 'default_title' | 'default_body'>;

export type PreviewRequest = Pick<
  CaseTypeDto,
  'family' | 'fields' | 'required_fields' | 'title' | 'body'
>;

export interface ReleaseText {
  title: string;
  body: string;
}

export type TemplateProblemKind =
  | 'unbalanced_brackets'
  | 'unknown_token'
  | 'field_not_selected'
  | 'optional_outside_brackets'
  | 'brackets_without_token'
  | 'phone_number';

export interface TemplateProblem {
  kind: TemplateProblemKind;
  text: string | null;
}

export interface ReleasePreviewDto {
  complete: ReleaseText | null;
  minimal: ReleaseText | null;
  problems: TemplateProblem[];
}

export const FAMILY_LABELS: Record<CaseFamily, string> = {
  living: 'Personne vivante',
  deceased: 'Personne décédée',
};

/** Un décès garde une couleur neutre. */
export const FAMILY_TONES: Record<CaseFamily, Tone> = { living: 'teal', deceased: 'neutral' };

export const FIELD_LABELS: Record<DictionaryField, string> = {
  full_name: 'Nom et prénoms',
  nickname: "Surnom ou nom d'usage",
  sex: 'Sexe',
  age: "Âge ou tranche d'âge",
  birth_date: 'Date de naissance',
  origin: "Ville ou région d'origine",
  admission_date: "Date d'admission",
  care_end_date: 'Date de fin de soins',
  death_or_deposit_date: 'Date du décès ou du dépôt',
  disposition_deadline: 'Date limite avant dispositions',
  circumstance: 'Circonstance générale',
  descriptive_signs: 'Signes descriptifs non médicaux',
  companion_present: 'Accompagnant présent',
  depositing_authority: 'Autorité ayant déposé le corps',
  origin_service: "Service d'origine",
  information_source: "Source de l'information",
  internal_notes: 'Notes internes',
};

export const REASON_LABELS: Record<ClosureReason, string> = {
  relatives_found: 'Des proches se sont manifestés',
  identity_confirmed: 'Identité confirmée',
  transferred: 'Transfert vers un autre établissement',
  body_returned: 'Corps remis à la famille',
  dispositions_taken: "Dispositions prises par l'établissement",
  no_follow_up: 'Pas de suite après le délai',
  other: 'Autre motif',
};

/** Texte des boutons qui insèrent une information dans un avis. */
export const TOKEN_LABELS: Record<string, string> = {
  nom: 'Nom',
  surnom: 'Surnom',
  personne: 'un homme / une femme',
  e: 'Accord « e »',
  il: 'il / elle',
  age: 'Âge',
  date_naissance: 'Date de naissance',
  origine: 'Origine',
  date_admission: "Date d'admission",
  date_fin_soins: 'Fin de soins',
  deces_ou_depot: 'Décès ou dépôt',
  delai: 'Date limite',
  circonstance: 'Circonstance',
  signes: 'Signes descriptifs',
};

const PROBLEM_TEXTS: Record<TemplateProblemKind, (text: string) => string> = {
  unbalanced_brackets: () => "Un crochet ou une accolade n'est pas fermé.",
  unknown_token: (t) => `${t} n'existe pas. Utilisez les boutons d'insertion.`,
  field_not_selected: (t) =>
    `${t} : cette information n'est pas dans la fiche. Cochez-la, ou retirez-la du texte.`,
  optional_outside_brackets: (t) =>
    `${t} peut manquer. Mettez le passage entre crochets, ou rendez cette information obligatoire.`,
  brackets_without_token: (t) =>
    `${t} s'affichera toujours. Retirez les crochets, ou ajoutez-y une information.`,
  phone_number: (t) => `Retirez le numéro ${t} : le téléphone officiel est ajouté automatiquement.`,
};

export function problemText({ kind, text }: TemplateProblem): string {
  return PROBLEM_TEXTS[kind](text ?? '');
}
