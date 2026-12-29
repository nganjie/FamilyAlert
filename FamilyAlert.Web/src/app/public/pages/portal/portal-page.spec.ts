import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ApiError } from '../../../core/api/api-error';
import { ReleaseListItem, ReleasesApi } from '../../data-access/releases-api';
import { SearchesApi } from '../../data-access/searches-api';
import { PublicModule } from '../../public-module';
import { PortalPage } from './portal-page';

const ITEM: ReleaseListItem = {
  code: 'abc234',
  title: 'Recherche des proches',
  excerpt: 'Une femme portant une robe bleue',
  reference: 'HF-2026-0001',
  establishment_name: 'Hôpital fictif',
  establishment_city: 'Ville',
  region: 'littoral',
  family: 'living',
  published_at: '2026-01-03T00:00:00Z',
};

const pageOf = (total: number) => ({
  meta: { offset: 0, limit: 12, total },
  data: total ? [ITEM] : [],
});

describe('PortalPage', () => {
  async function open(url: string, total = 1, isOpen = true) {
    const api = {
      search: vi.fn().mockResolvedValue(pageOf(total)),
      establishments: vi
        .fn()
        .mockResolvedValue([{ id: 'e1', name: 'Hôpital fictif', city: 'Ville' }]),
    };
    TestBed.configureTestingModule({
      imports: [PublicModule],
      providers: [
        provideRouter([{ path: '', component: PortalPage }]),
        { provide: ReleasesApi, useValue: api },
        { provide: SearchesApi, useValue: { isOpen: vi.fn().mockResolvedValue(isOpen) } },
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    await harness.fixture.whenStable();
    const page = harness.routeNativeElement!;
    return { api, page, harness, router: TestBed.inject(Router) };
  }

  it('montre les avis en cours et mène à leur page', async () => {
    const { page } = await open('/');
    expect(page.textContent).toContain('1 avis');
    expect(page.querySelector('a[href="/avis/abc234"]')!.textContent).toContain('robe bleue');
  });

  it('propose une demande de recherche seulement si elle est possible', async () => {
    expect((await open('/')).page.querySelector('a[href="/je-cherche"]')).not.toBeNull();
    TestBed.resetTestingModule();
    expect((await open('/', 1, false)).page.querySelector('a[href="/je-cherche"]')).toBeNull();
  });

  it("reprend les critères et la page dans l'adresse", async () => {
    const { api, page } = await open(
      '/?q=robe&situation=deceased&region=centre&etablissement=e1&periode=30&page=3',
    );
    expect(api.search).toHaveBeenCalledExactlyOnceWith({
      q: 'robe',
      family: 'deceased',
      region: 'centre',
      establishment: 'e1',
      days: '30',
      offset: 24,
      limit: 12,
    });
    expect(page.querySelector<HTMLInputElement>('#q')!.value).toBe('robe');
    expect(page.textContent).toContain('Filtrer (3)');
  });

  it("écrit la recherche dans l'adresse et revient à la première page", async () => {
    const { api, page, harness, router } = await open('/?page=2');
    const input = page.querySelector<HTMLInputElement>('#q')!;
    input.value = ' Awa ';
    input.dispatchEvent(new Event('input'));
    page.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await harness.fixture.whenStable();

    expect(router.url).toBe('/?q=Awa');
    expect(api.search).toHaveBeenLastCalledWith(expect.objectContaining({ q: 'Awa', offset: 0 }));
  });

  it("explique qu'une recherche vide ne porte que sur les avis en cours", async () => {
    const { page } = await open('/?q=inconnu', 0);
    expect(page.textContent).toContain('Seuls les avis en cours');
  });

  it("propose de réessayer sans montrer d'anciens résultats", async () => {
    const { api, page, harness, router } = await open('/');
    api.search.mockRejectedValue(new ApiError('network', 0));
    await router.navigateByUrl('/?q=autre');
    await harness.fixture.whenStable();
    expect(page.textContent).toContain('Réessayer');
    expect(page.textContent).not.toContain('robe bleue');
  });
});
