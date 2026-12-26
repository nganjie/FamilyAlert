import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth-service';
import { ME } from '../../../core/auth/testing';
import { chartPoints, readableDuration } from '../../../shared/statistics';
import { Statistics, StatisticsApi } from '../../data-access/statistics-api';
import { WorkspaceModule } from '../../workspace-module';
import { StatisticsPage } from './statistics-page';

const DATA: Statistics = {
  from: '2026-01-01',
  cases_opened: 4,
  cases_published: 3,
  publication_hours: 3.2,
  decisions: 5,
  decision_hours: 0.5,
  returns: 1,
  cases_online: 2,
  feedback_received: 5,
  feedback_from_form: 2,
  media_sent: 6,
  media_failed: 1,
  audience: { views: 42, shares: 7 },
  trend: [
    { start: '2026-01-01', views: 40 },
    { start: '2026-01-02', views: 2 },
  ],
  closures: [{ reason: 'relatives_found', count: 2 }],
  top_releases: [{ case_id: 'c1', reference: 'HF-2026-0001', views: 40, shares: 7 }],
};
const EMPTY: Statistics = {
  ...DATA,
  cases_opened: 0,
  cases_published: 0,
  publication_hours: null,
  decision_hours: null,
  cases_online: 0,
  audience: { views: 0, shares: 0 },
  closures: [],
  top_releases: [],
};

describe('StatisticsPage', () => {
  async function open(data: Statistics, permissions = ['read_cases']) {
    const get = vi.fn().mockResolvedValue(data);
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([]),
        { provide: StatisticsApi, useValue: { get } },
        {
          provide: AuthService,
          useValue: { me: () => ME, can: (p: string) => permissions.includes(p) },
        },
      ],
    });
    const fixture = TestBed.createComponent(StatisticsPage);
    await fixture.whenStable();
    return { fixture, get, root: fixture.nativeElement as HTMLElement };
  }

  it('montre les chiffres, et les mêmes valeurs en tableau', async () => {
    const { root } = await open(DATA);
    const text = root.textContent.replace(/\s+/g, ' ');
    expect(text).toMatch(/2[.,]5 par avis en ligne/);
    expect(text).toContain('1 sur 5 décisions');
    expect([...root.querySelectorAll('td')].map((c) => c.textContent)).toEqual(['40', '2']);
    expect(root.querySelector('a[href="/espace/dossiers/c1"]')).not.toBeNull();
  });

  it("n'invente aucun chiffre sans donnée, et ne lie rien à qui ne lit pas les dossiers", async () => {
    const { root } = await open(EMPTY);
    expect(root.querySelector('fa-column-chart')).toBeNull();
    expect(root.textContent).toContain('Aucune consultation sur cette période.');
    expect(root.querySelector('.details dd')!.textContent).toContain('—');
    TestBed.resetTestingModule();
    const admin = await open(DATA, ['administer']);
    expect(admin.root.textContent).toContain('HF-2026-0001');
    expect(admin.root.querySelector('a[href*="dossiers"]')).toBeNull();
  });

  it('garde la dernière période choisie, même si une ancienne réponse arrive après', async () => {
    const { fixture, get, root } = await open(DATA);
    let late!: (data: Statistics) => void;
    get.mockReturnValueOnce(new Promise<Statistics>((resolve) => (late = resolve)));
    get.mockResolvedValueOnce({ ...DATA, cases_published: 99 });
    const [, quarter, year] = root.querySelectorAll<HTMLInputElement>('.segmented input');
    quarter.click();
    year.click();
    await Promise.resolve();
    late({ ...DATA, cases_published: 11 });
    await fixture.whenStable();
    expect(get.mock.calls.map(([p]) => p as string)).toEqual(['month', 'quarter', 'year']);
    expect(root.querySelector('.stat strong')!.textContent).toBe('99');
  });

  it('écrit durées et dates simplement', () => {
    expect([null, 0.5, 3.2, 47, 72].map(readableDuration)).toEqual([
      '—',
      '30 min',
      '3 h',
      '47 h',
      '3 jours',
    ]);
    const trend = [{ start: '2026-03-01', views: 1 }];
    expect(chartPoints(trend, 'month')[0].label).toBe('le 1 mars');
    expect(chartPoints(trend, 'quarter')[0].label).toBe('du 1 mars au 7 mars');
    expect(chartPoints(trend, 'year')[0].label).toBe('en mars 2026');
  });
});
