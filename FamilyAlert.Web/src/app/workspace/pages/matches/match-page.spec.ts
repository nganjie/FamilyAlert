import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { MatchDetail } from '../../data-access/matches';
import { MatchesApi } from '../../data-access/matches-api';
import { ToDoService } from '../../data-access/to-do-service';
import { WorkspaceModule } from '../../workspace-module';
import { MatchPage } from './match-page';
import { stubDialog } from '../../../../testing/dialog';

registerLocaleData(localeFr);

const MATCH = {
  id: 'piste-1',
  case: {
    id: 'dossier-1',
    reference: 'HF-2026-0001',
    family: 'living',
    full_name: 'Personne Fictive',
    nickname: null,
    sex: 'male',
    age_from: 38,
    age_to: 42,
    is_age_estimated: true,
  },
  compared: {
    origin: null,
    admission_date: '2026-01-02',
    death_or_deposit_date: null,
    descriptive_signs: null,
    city: 'Ville',
  },
  search_reference: 'RCH-ABCDEF',
  relationship: 'family',
  person: {
    situation: 'unknown',
    full_name: 'Personne Fictif',
    nickname: null,
    sex: 'male',
    age: 40,
    origin: 'Village',
    last_news_date: null,
    last_city: null,
    last_region: null,
    descriptive_signs: null,
  },
  score: 78,
  criteria: [
    { kind: 'full_name', result: 'partial', points: 28, max_points: 35 },
    { kind: 'sex', result: 'match', points: 10, max_points: 10 },
  ],
  status: 'proposed',
  can_view_contact: false,
  decided_by: null,
  decided_at: null,
  comment: null,
  created_at: '2026-01-03T08:00:00Z',
} as unknown as MatchDetail;

describe("examen d'une piste", () => {
  beforeEach(stubDialog);

  async function open(match: Partial<MatchDetail> = {}, overrides: Record<string, unknown> = {}) {
    const api = {
      get: vi.fn().mockResolvedValue({ ...MATCH, ...match }),
      accept: vi.fn().mockResolvedValue(MATCH),
      confirm: vi.fn().mockResolvedValue(MATCH),
      dismiss: vi.fn().mockResolvedValue(MATCH),
      contact: vi.fn().mockResolvedValue({ name: 'Demandeur Fictif', phone: '+237600000000' }),
      ...overrides,
    };
    const toDo = { refresh: vi.fn().mockResolvedValue(true) };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'piste-1' }) } },
        },
        { provide: MatchesApi, useValue: api },
        { provide: ToDoService, useValue: toDo },
      ],
    });
    const fixture = TestBed.createComponent(MatchPage);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;
    const click = async (text: string) => {
      [...page.querySelectorAll('button')].find((b) => b.textContent!.includes(text))!.click();
      await fixture.whenStable();
    };
    return { api, toDo, page, click };
  }

  it('compare la demande et le dossier, sans deviner ce qui manque', async () => {
    const { page } = await open();
    const rows = [...page.querySelectorAll('tbody tr')].map((r) => r.textContent!);
    expect(rows.find((r) => r.includes('Nom'))).toContain('Proche');
    expect(rows.find((r) => r.includes('Sexe'))).toContain('Concorde');
    expect(rows.find((r) => r.includes('Origine'))).toContain('Non comparé');
    expect(page.textContent).toContain("Une piste n'est pas une identification");
  });

  it('ne propose ni les coordonnées ni la confirmation avant un premier avis', async () => {
    const { api, page, click, toDo } = await open();
    expect(page.textContent).not.toContain('Voir les coordonnées');
    expect(page.textContent).not.toContain('Confirmer…');
    await click("C'est plausible");
    expect(api.accept).not.toHaveBeenCalled();
    await click("Oui, c'est plausible");
    expect(api.accept).toHaveBeenCalledExactlyOnceWith('piste-1');
    expect(toDo.refresh).toHaveBeenCalled();
  });

  it('montre les coordonnées seulement à la demande', async () => {
    const { api, page, click } = await open({ status: 'plausible', can_view_contact: true });
    expect(api.contact).not.toHaveBeenCalled();
    await click('Voir les coordonnées');
    expect(page.querySelector('a[href="tel:+237600000000"]')).not.toBeNull();
  });

  it('relit la piste quand un collègue a déjà décidé', async () => {
    const { api, page, click } = await open(
      {},
      { dismiss: vi.fn().mockRejectedValue(new ApiError('match.already_decided', 409)) },
    );
    await click('Écarter…');
    await click('Écarter la piste');
    expect(api.dismiss).toHaveBeenCalledExactlyOnceWith('piste-1', null);
    expect(api.get).toHaveBeenCalledTimes(2);
    expect(page.textContent).toContain("Quelqu'un vient de décider");
  });

  it('ne montre plus rien de la personne quand la piste a expiré', async () => {
    const { page } = await open({ status: 'expired', person: null });
    expect(page.querySelector('table')).toBeNull();
    expect(page.textContent).toContain("n'est plus affichée");
  });
});
