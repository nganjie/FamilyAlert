import { actionsOf, daysOf, JournalChange, JournalEntry, lineOf } from './journal';

const entry = (values: Partial<JournalEntry>): JournalEntry => ({
  id: 'l1',
  at: '2026-01-03T10:00:00Z',
  actor_type: 'user',
  actor_id: 'u1',
  actor: 'Personne fictive',
  entity_type: 'case',
  action: 'updated',
  case_id: 'c1',
  reference: 'HF-2026-0001',
  subject: null,
  role: null,
  changes: [],
  ...values,
});
const change = (
  field: string,
  new_value: string | null,
  old_value: string | null = null,
): JournalChange => ({ field, is_masked: false, old_value, new_value });
const title = (values: Partial<JournalEntry>) => lineOf(entry(values))?.title;

describe('Journal', () => {
  it('dit chaque action en clair, avec les mots du reste du site', () => {
    const version = { entity_type: 'release_version' };
    expect(title({ ...version, action: 'created', changes: [change('number', '2')] })).toBe(
      'Avis n° 2 envoyé pour validation',
    );
    expect(
      title({
        ...version,
        changes: [change('status', 'NeedsCorrection'), change('correction_reason', 'DataToRemove')],
      }),
    ).toBe('Avis à corriger : Donnée à retirer');
    expect(
      title({
        entity_type: 'case_event',
        action: 'created',
        changes: [change('kind', 'Closed'), change('closure_reason', 'NoFollowUp')],
      }),
    ).toMatch(/^Dossier clôturé : /);
    expect(title({ entity_type: 'feedback', action: 'contact_viewed' })).toContain('Coordonnées');
    expect(
      title({ entity_type: 'user_role', action: 'deleted', role: 'Validation', subject: 'X' }),
    ).toBe('Rôle « Validation » retiré à X');
  });

  it('montre les droits ajoutés et retirés, et les réglages avant et après', () => {
    expect(
      lineOf(
        entry({
          entity_type: 'role',
          changes: [change('permissions', 'ReadCases, CloseCases', 'ReadCases, EditCases')],
        }),
      )!.details,
    ).toEqual(['Ajouté : Clôturer un dossier', 'Retiré : Créer et modifier les dossiers']);
    expect(
      lineOf(
        entry({
          entity_type: 'establishment',
          changes: [
            change('city', 'Yaoundé', 'Douala'),
            change('allows_self_approval', 'True', 'False'),
          ],
        }),
      )!.details,
    ).toEqual(['Ville : Douala → Yaoundé', 'Valider ses propres avis : non → oui']);
  });

  it("réunit ce qu'une personne a fait d'un coup, l'essentiel en premier", () => {
    const actions = actionsOf([
      entry({
        id: 'a',
        entity_type: 'publication',
        action: 'created',
        subject: 'Radio fictive',
        changes: [change('channel', 'Media')],
      }),
      entry({ id: 'b', entity_type: 'release_version', changes: [change('status', 'Published')] }),
      entry({ id: 'c', changes: [change('public_code', 'abc')] }),
      entry({ id: 'd', actor_type: 'system', actor_id: null, actor: null, action: 'created' }),
    ]);
    expect(actions.map((a) => [a.actor, a.icon, a.lines.map((l) => l.title)])).toEqual([
      ['Personne fictive', 'globe', ['Avis publié', 'Envoi demandé : Radio fictive']],
      ['Automatique', 'folder-open', ['Dossier ouvert']],
    ]);
  });

  it("classe par jour du Cameroun, pas par jour de l'appareil", () => {
    const actions = actionsOf([
      entry({ id: 'a', at: '2026-01-03T23:30:00Z', action: 'created' }),
      entry({ id: 'b', at: '2026-01-03T22:30:00Z', action: 'created' }),
    ]);
    expect(daysOf(actions).map((d) => d.day)).toEqual([
      'dimanche 4 janvier 2026',
      'samedi 3 janvier 2026',
    ]);
  });
});
