import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SearchDetail, SearchModerationApi } from '../../data-access/searches-api';
import { SuperAdminModule } from '../../super-admin-module';
import { MatchingSettingsPage } from './matching-settings-page';
import { SearchDetailPage } from './search-detail-page';
import { stubDialog } from '../../../../testing/dialog';

const DETAIL = {
  id: 'demande-1',
  reference: 'RCH-ABCDEF',
  status: 'active',
  person: { situation: 'unknown', full_name: 'Personne Fictive', age: null },
  relationship: 'family',
  attempts: 2,
  last_analyzed_at: null,
  next_analysis_at: null,
  from_same_phone: 1,
  proposals: 3,
  disable_reason: null,
  disable_comment: null,
  reports: [
    {
      kind: 'establishment',
      by: 'Hôpital fictif',
      comment: 'Demande étrange',
      at: '2026-01-03T08:00:00Z',
      is_handled: false,
    },
  ],
  created_at: '2026-01-03T08:00:00Z',
  ended_at: null,
} as unknown as SearchDetail;

describe('modération des recherches', () => {
  beforeEach(stubDialog);

  async function open(url: string) {
    const overview = {
      judged: 4,
      plausible: 1,
      settings: { threshold: 60, proposals_per_analysis: 3, analysis_days: [0, 1, 3] },
    };
    const api = {
      get: vi.fn().mockResolvedValue(DETAIL),
      disable: vi.fn().mockResolvedValue(DETAIL),
      clearReports: vi.fn().mockResolvedValue(DETAIL),
      overview: vi.fn().mockResolvedValue(overview),
      saveSettings: vi.fn().mockResolvedValue(overview),
    };
    TestBed.configureTestingModule({
      imports: [SuperAdminModule],
      providers: [
        provideRouter([
          { path: 'reglages', component: MatchingSettingsPage },
          { path: 'recherches/:id', component: SearchDetailPage },
        ]),
        { provide: SearchModerationApi, useValue: api },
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
    const click = async (text: string) => {
      [...page.querySelectorAll('button')].find((b) => b.textContent!.includes(text))!.click();
      await harness.fixture.whenStable();
    };
    return { api, page, fill, click };
  }

  it('arrête une demande avec un motif, précisé quand il est autre', async () => {
    const { api, page, fill, click } = await open('/recherches/demande-1');
    expect(page.textContent).toContain('Demande étrange');
    await click('Arrêter la demande…');
    fill('reason', 'other');
    const confirm = () =>
      [...page.querySelectorAll<HTMLButtonElement>('dialog button')]
        .find((b) => b.textContent!.includes('Arrêter la demande'))!
        .click();
    confirm();
    expect(api.disable).not.toHaveBeenCalled();
    fill('comment', 'Demande retirée par la famille');
    confirm();
    expect(api.disable).toHaveBeenCalledExactlyOnceWith(
      'demande-1',
      'other',
      'Demande retirée par la famille',
    );
  });

  it('classe les signalements', async () => {
    const { api, click } = await open('/recherches/demande-1');
    await click("Rien d'anormal");
    expect(api.clearReports).toHaveBeenCalledExactlyOnceWith('demande-1');
  });

  it('refuse des jours qui ne se suivent pas', async () => {
    const { api, fill, click } = await open('/reglages');
    fill('days', '0, 7, 3');
    await click('Enregistrer');
    expect(api.saveSettings).not.toHaveBeenCalled();
    fill('days', '0, 3, 7');
    await click('Enregistrer');
    expect(api.saveSettings).toHaveBeenCalledExactlyOnceWith({
      threshold: 60,
      proposals_per_analysis: 3,
      analysis_days: [0, 3, 7],
    });
  });
});
