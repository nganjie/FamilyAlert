import { ageText, personName, PersonSummary } from './cases';

describe('Nom affiché', () => {
  const person: PersonSummary = {
    full_name: null,
    nickname: null,
    sex: null,
    age_from: null,
    age_to: null,
    is_age_estimated: false,
  };

  it('décrit la personne quand son nom manque', () => {
    expect(personName({ ...person, full_name: 'Awa EXEMPLE', nickname: 'Tantine' })).toBe(
      'Awa EXEMPLE',
    );
    expect(personName({ ...person, nickname: 'Tantine' })).toBe('Tantine');
    expect(personName({ ...person, sex: 'female', age_from: 40, is_age_estimated: true })).toBe(
      'Femme, environ 40 ans',
    );
    expect(personName({ ...person, sex: 'male' })).toBe('Homme non identifié');
    expect(personName(person)).toBe('Personne non identifiée');
  });

  it("écrit l'âge ou sa tranche", () => {
    expect(ageText({ ...person, age_from: 1 })).toBe('1 an');
    expect(ageText({ ...person, age_from: 30, age_to: 40 })).toBe('30 à 40 ans');
    expect(ageText(person)).toBeNull();
  });
});
