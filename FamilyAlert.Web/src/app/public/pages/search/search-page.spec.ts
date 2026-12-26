import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ApiError } from '../../../core/api/api-error';
import { MySearch, SearchesApi } from '../../data-access/searches-api';
import { PublicModule } from '../../public-module';
import { MySearchPage } from './my-search-page';
import { SearchPage } from './search-page';
import { stubDialog } from '../../../../testing/dialog';

const SEARCH: MySearch = {
  reference: 'RCH-ABCDEF',
  status: 'active',
  next_analysis_at: '2026-01-04T08:00:00Z',
  can_reactivate: false,
  person: {
    situation: 'unknown',
    full_name: 'Personne Fictive',
    nickname: null,
    sex: 'male',
    age: 40,
    origin: null,
    last_news_date: null,
    last_city: 'Ville',
    last_region: 'littoral',
    descriptive_signs: null,
  },
  created_at: '2026-01-03T08:00:00Z',
  version: 3,
};

const SESSION = { session: 'session-1', tracking_code: 'suivi1', reference: 'RCH-ABCDEF' };

describe('demande de recherche', () => {
  beforeEach(stubDialog);

  async function open(url: string, overrides: Record<string, unknown> = {}) {
    const api = {
      isOpen: vi.fn().mockResolvedValue(true),
      submit: vi.fn().mockResolvedValue({ id: 'demande-1' }),
      resendCode: vi.fn().mockResolvedValue(undefined),
      confirm: vi.fn().mockResolvedValue(SESSION),
      sendTrackingCode: vi.fn().mockResolvedValue(undefined),
      openSession: vi.fn().mockResolvedValue(SESSION),
      mine: vi.fn().mockResolvedValue(SEARCH),
      update: vi.fn().mockResolvedValue(SEARCH),
      act: vi.fn().mockResolvedValue({ ...SEARCH, status: 'resolved' }),
      ...overrides,
    };
    TestBed.configureTestingModule({
      imports: [PublicModule],
      providers: [
        provideRouter([
          { path: 'je-cherche', component: SearchPage },
          { path: 'ma-recherche/:code', component: MySearchPage },
        ]),
        { provide: SearchesApi, useValue: api },
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    await harness.fixture.whenStable();
    const page = harness.routeNativeElement!;
    const fill = (id: string, value: string) => {
      const field = page.querySelector<HTMLInputElement>(`#${id}`)!;
      field.value = value;
      field.dispatchEvent(new Event(field.tagName === 'SELECT' ? 'change' : 'input'));
    };
    const send = async () => {
      page.querySelector('form')!.dispatchEvent(new Event('submit'));
      await harness.fixture.whenStable();
    };
    const click = async (text: string) => {
      [...page.querySelectorAll('button')].find((b) => b.textContent!.includes(text))!.click();
      await harness.fixture.whenStable();
    };
    return { api, page, fill, send, click };
  }

  beforeEach(() => sessionStorage.clear());

  it('refuse une description trop vague avant tout envoi', async () => {
    const { page, fill, send } = await open('/je-cherche');
    fill('age', '40');
    await send();
    expect(page.textContent).toContain('Donnez au moins un nom');
    expect(page.querySelector('#phone')).toBeNull();
  });

  it("n'envoie la demande qu'avec l'accord, puis la lance avec le code", async () => {
    const { api, page, fill, send } = await open('/je-cherche');
    fill('full-name', ' Personne Fictive ');
    await send();
    fill('relationship', 'family');
    fill('name', 'Demandeur Fictif');
    fill('phone', '600000000');
    await send();
    expect(api.submit).not.toHaveBeenCalled();
    expect(page.textContent).toContain('Votre accord est nécessaire');

    page.querySelector<HTMLInputElement>('input[type=checkbox]')!.click();
    await send();
    expect(api.submit).toHaveBeenCalledExactlyOnceWith(
      expect.objectContaining({
        consent: true,
        relationship: 'family',
        person: expect.objectContaining({
          full_name: 'Personne Fictive',
          age: null,
          sex: null,
          situation: 'unknown',
        }),
      }),
    );

    fill('code', '123456');
    await send();
    expect(api.confirm).toHaveBeenCalledExactlyOnceWith('demande-1', '123456');
    expect(page.textContent).toContain('RCH-ABCDEF');
    expect(page.querySelector('a[href="/ma-recherche/suivi1"]')).not.toBeNull();
  });

  it('ferme le formulaire quand aucun SMS ne peut partir', async () => {
    const { page } = await open('/je-cherche', { isOpen: vi.fn().mockResolvedValue(false) });
    expect(page.textContent).toContain('ne sont pas encore ouvertes');
    expect(page.querySelector('form')).toBeNull();
  });

  it('ouvre le suivi seulement avec le code reçu', async () => {
    const { api, page, fill, send, click } = await open('/ma-recherche/suivi1');
    expect(api.mine).not.toHaveBeenCalled();
    await click('Recevoir un code');
    fill('code', '654321');
    await send();
    expect(api.openSession).toHaveBeenCalledExactlyOnceWith('suivi1', '654321');
    expect(api.mine).toHaveBeenCalledExactlyOnceWith('session-1');
    expect(page.textContent).toContain('Personne Fictive');
  });

  it('demande un nouveau code quand la session a expiré', async () => {
    sessionStorage.setItem('fa.search.suivi1', 'ancienne');
    const { page } = await open('/ma-recherche/suivi1', {
      mine: vi.fn().mockRejectedValue(new ApiError('search.session_expired', 401)),
    });
    expect(page.textContent).toContain("l'accès s'est refermé");
    expect(page.textContent).toContain('Recevoir un code');
    expect(sessionStorage.getItem('fa.search.suivi1')).toBeNull();
  });

  it('termine la recherche après confirmation', async () => {
    sessionStorage.setItem('fa.search.suivi1', 'session-1');
    const { api, page, click } = await open('/ma-recherche/suivi1');
    await click("J'ai retrouvé la personne");
    expect(api.act).not.toHaveBeenCalled();
    await click('Oui, terminer la recherche');
    expect(api.act).toHaveBeenCalledExactlyOnceWith('session-1', 'resolve');
    expect(page.textContent).toContain('la personne est retrouvée');
    expect(page.textContent).not.toContain('Compléter');
  });
});
