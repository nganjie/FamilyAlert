import { formatDate } from '@angular/common';
import { Region, REGIONS } from './establishment-labels';
import { Sex, SEX_LABELS } from './person';
import { Tone } from './tone';

export type AssumedSituation = 'unknown' | 'living' | 'deceased';
export type SearchStatus = 'active' | 'resolved' | 'exhausted' | 'withdrawn' | 'disabled';

/** Personne recherchée. Une information inconnue reste vide. */
export interface SearchedPerson {
  situation: AssumedSituation;
  full_name: string | null;
  nickname: string | null;
  sex: Sex | null;
  age: number | null;
  origin: string | null;
  last_news_date: string | null;
  last_city: string | null;
  last_region: Region | null;
  descriptive_signs: string | null;
}

export const SITUATION_LABELS: Record<AssumedSituation, string> = {
  unknown: 'Je ne sais pas',
  living: 'Peut-être hospitalisée',
  deceased: 'Peut-être décédée',
};

export const SEARCH_STATUS_LABELS: Record<SearchStatus, string> = {
  active: 'En cours',
  resolved: 'Personne retrouvée',
  exhausted: 'Terminée',
  withdrawn: 'Retirée',
  disabled: 'Arrêtée',
};

export const SEARCH_STATUS_TONES: Record<SearchStatus, Tone> = {
  active: 'teal',
  resolved: 'sky',
  exhausted: 'amber',
  withdrawn: 'neutral',
  disabled: 'coral',
};

export const ageOf = (age: number) => `${age} ${age > 1 ? 'ans' : 'an'}`;

export const dayOf = (date: string) => formatDate(date, 'd MMMM y', 'fr');

export function placeOf(person: SearchedPerson): string | null {
  const region = person.last_region && REGIONS[person.last_region];
  return [person.last_city, region].filter(Boolean).join(', ') || null;
}

/** Ce qui est connu de la personne, prêt à lire. */
export function describe(person: SearchedPerson): { label: string; value: string }[] {
  const rows: [string, string | null][] = [
    ['Situation', person.situation === 'unknown' ? null : SITUATION_LABELS[person.situation]],
    ['Nom', person.full_name],
    ['Surnom', person.nickname],
    ['Sexe', person.sex && SEX_LABELS[person.sex]],
    ['Âge', person.age === null ? null : ageOf(person.age)],
    ['Origine', person.origin],
    ['Dernières nouvelles', person.last_news_date && dayOf(person.last_news_date)],
    ['Dernier lieu connu', placeOf(person)],
    ['Signes', person.descriptive_signs],
  ];
  return rows.flatMap(([label, value]) => (value === null ? [] : [{ label, value }]));
}
