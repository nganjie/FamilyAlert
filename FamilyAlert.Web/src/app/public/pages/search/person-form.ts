import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Region } from '../../../shared/establishment-labels';
import { Sex } from '../../../shared/person';
import { AssumedSituation, SearchedPerson } from '../../../shared/searches';

export function createPersonForm(forms: NonNullableFormBuilder) {
  return forms.group({
    situation: 'unknown' as AssumedSituation,
    full_name: ['', Validators.maxLength(100)],
    nickname: ['', Validators.maxLength(60)],
    sex: '' as Sex | '',
    age: [null as number | null, [Validators.min(0), Validators.max(120)]],
    origin: ['', Validators.maxLength(100)],
    last_news_date: '',
    last_city: ['', Validators.maxLength(100)],
    last_region: '' as Region | '',
    descriptive_signs: ['', Validators.maxLength(300)],
  });
}

export type PersonForm = ReturnType<typeof createPersonForm>;

export function readPerson(form: PersonForm): SearchedPerson {
  const value = form.getRawValue();
  return {
    situation: value.situation,
    full_name: value.full_name.trim() || null,
    nickname: value.nickname.trim() || null,
    sex: value.sex || null,
    age: value.age,
    origin: value.origin.trim() || null,
    last_news_date: value.last_news_date || null,
    last_city: value.last_city.trim() || null,
    last_region: value.last_region || null,
    descriptive_signs: value.descriptive_signs.trim() || null,
  };
}

export function fillPerson(form: PersonForm, person: SearchedPerson): void {
  form.reset({
    situation: person.situation,
    full_name: person.full_name ?? '',
    nickname: person.nickname ?? '',
    sex: person.sex ?? '',
    age: person.age,
    origin: person.origin ?? '',
    last_news_date: person.last_news_date ?? '',
    last_city: person.last_city ?? '',
    last_region: person.last_region ?? '',
    descriptive_signs: person.descriptive_signs ?? '',
  });
}

/** Même règle que le serveur : un nom, un surnom, ou l'âge avec un lieu. */
export function isTooVague(person: SearchedPerson): boolean {
  return (
    !person.full_name &&
    !person.nickname &&
    (person.age === null || !(person.origin || person.last_city || person.last_region))
  );
}

/** Aujourd'hui au Cameroun, à une heure de l'heure universelle toute l'année. */
export function today(): string {
  return new Date(Date.now() + 3_600_000).toISOString().slice(0, 10);
}
