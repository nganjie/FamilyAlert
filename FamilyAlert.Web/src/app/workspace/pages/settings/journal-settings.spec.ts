import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth-service';
import { ME } from '../../../core/auth/testing';
import { JournalApi } from '../../data-access/journal-api';
import { JournalEntry, JournalPage } from '../../data-access/journal';
import { WorkspaceModule } from '../../workspace-module';
import { JournalSettings } from './journal-settings';

const line = (id: string, at = '2026-01-03T10:00:00Z'): JournalEntry => ({
  id,
  at,
  actor_type: 'user',
  actor_id: 'u1',
  actor: 'Personne fictive',
  entity_type: 'case',
  action: 'created',
  case_id: 'c1',
  reference: 'HF-2026-0001',
  subject: null,
  role: null,
  changes: [],
});
const page = (entries: JournalEntry[], has_more = false): JournalPage => ({
  entries,
  has_more,
  actors: [{ id: 'u1', name: 'Personne fictive' }],
});

describe('JournalSettings', () => {
  async function open(first: JournalPage, permissions = ['administer']) {
    const search = vi.fn().mockResolvedValue(first);
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([]),
        { provide: JournalApi, useValue: { search } },
        {
          provide: AuthService,
          useValue: { me: () => ME, can: (p: string) => permissions.includes(p) },
        },
      ],
    });
    const fixture = TestBed.createComponent(JournalSettings);
    const root = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    return { fixture, root, search };
  }

  it('reprend après la dernière ligne lue et garde ce qui est affiché', async () => {
    const { fixture, root, search } = await open(page([line('a')], true));
    search.mockResolvedValueOnce(page([line('b', '2026-01-02T10:00:00Z')]));
    [...root.querySelectorAll('button')]
      .find((b) => b.textContent.includes('Voir la suite'))!
      .click();
    await fixture.whenStable();
    expect(search.mock.lastCall![0]).toMatchObject({ before: 'a' });
    expect(root.querySelectorAll('.rows > li').length).toBe(2);
    expect(root.textContent).not.toContain('Voir la suite');
  });

  it('repart du début quand un filtre change', async () => {
    const { fixture, root, search } = await open(page([line('a')], true));
    search.mockResolvedValueOnce(page([]));
    root.querySelectorAll<HTMLInputElement>('.chips input')[1].click();
    await fixture.whenStable();
    expect(search.mock.lastCall![0]).toMatchObject({ topic: 'releases' });
    expect(search.mock.lastCall![0]).not.toHaveProperty('before');
    expect(root.textContent).toContain('Aucune action à afficher.');
  });

  it("ne lie un dossier que pour qui peut l'ouvrir", async () => {
    const { root } = await open(page([line('a')]));
    expect(root.textContent).toContain('HF-2026-0001');
    expect(root.querySelector('a[href*="dossiers"]')).toBeNull();
    TestBed.resetTestingModule();
    const reader = await open(page([line('a')]), ['administer', 'read_cases']);
    expect(reader.root.querySelector('a[href="/espace/dossiers/c1"]')).not.toBeNull();
  });
});
