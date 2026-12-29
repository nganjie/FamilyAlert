import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ApiError } from '../../../core/api/api-error';
import { ReleasePageData, ReleasesApi } from '../../data-access/releases-api';
import { PublicModule } from '../../public-module';
import { PortalPage } from '../portal/portal-page';
import { ReleasePage } from './release-page';

const ONLINE: ReleasePageData = {
  release: {
    content: {
      title: 'Titre & avis',
      body: 'Texte validé',
      reference: 'HF-2026-0001',
      establishment_name: 'Hôpital fictif',
      establishment_city: 'Ville',
      establishment_phone: '+237600000000',
    },
    family: 'living',
    published_at: '2026-01-03T00:00:00Z',
  },
  contact: null,
};

const CLOSED: ReleasePageData = {
  release: null,
  contact: {
    establishment_name: 'Hôpital fictif',
    establishment_city: 'Ville',
    establishment_phone: '+237600000001',
  },
};

const robots = () => document.head.querySelector('meta[name=robots]')?.getAttribute('content');
const canonical = () => document.head.querySelector<HTMLLinkElement>('link[rel=canonical]')?.href;

describe('ReleasePage', () => {
  async function open(get: () => Promise<ReleasePageData>) {
    const count = vi.fn().mockResolvedValue(undefined);
    TestBed.configureTestingModule({
      imports: [PublicModule],
      providers: [
        provideRouter([
          { path: 'avis/:code', component: ReleasePage },
          { path: '', component: PortalPage },
        ]),
        {
          provide: ReleasesApi,
          useValue: {
            get: vi.fn(get),
            count,
            search: vi.fn().mockReturnValue(new Promise(() => undefined)),
            establishments: vi.fn().mockResolvedValue([]),
          },
        },
      ],
    });
    const harness = await RouterTestingHarness.create('/avis/abc234');
    await harness.fixture.whenStable();
    return { count, harness, page: harness.routeNativeElement! };
  }

  it("montre l'avis, le téléphone et des liens de partage sans script", async () => {
    const { harness, page } = await open(() => Promise.resolve(ONLINE));
    expect(page.querySelector('h1')!.textContent).toContain('Titre & avis');
    expect(page.textContent).toContain('Texte validé');
    expect(page.querySelectorAll('a[href="tel:+237600000000"]').length).toBeGreaterThan(0);
    const whatsapp = page.querySelector<HTMLAnchorElement>('a[href^="https://wa.me/"]')!;
    expect(new URL(whatsapp.href).searchParams.get('text')).toContain('Titre & avis');
    expect(new URL(whatsapp.href).searchParams.get('text')).toContain('/avis/abc234');
    expect(document.title).toContain('Titre & avis');
    expect(canonical()).toContain('/avis/abc234');
    expect(robots()).toBeUndefined();

    await harness.navigateByUrl('/');
    expect(canonical()).toBeUndefined();
  });

  it("compte la consultation d'un avis en ligne et ses partages, jamais celle d'un avis fermé", async () => {
    sessionStorage.clear();
    const { count, page } = await open(() => Promise.resolve(ONLINE));
    const link = page.querySelector<HTMLAnchorElement>('a[href^="https://wa.me/"]')!;
    link.addEventListener('click', (event) => event.preventDefault());
    link.click();
    expect(count.mock.calls).toEqual([
      ['abc234', 'view'],
      ['abc234', 'whatsapp_share'],
    ]);

    TestBed.resetTestingModule();
    sessionStorage.clear();
    expect((await open(() => Promise.resolve(CLOSED))).count).not.toHaveBeenCalled();
  });

  it("ne garde que le contact d'un avis fermé, et demande de ne plus l'indexer", async () => {
    const { page, harness } = await open(() => Promise.resolve(CLOSED));
    expect(page.textContent).toContain("Cet avis n'est plus en cours");
    expect(page.querySelector('a[href="tel:+237600000001"]')).not.toBeNull();
    expect(page.textContent).not.toContain('Partager');
    expect(robots()).toBe('noindex');

    await harness.navigateByUrl('/');
    expect(robots()).toBeUndefined();
  });

  it('dit que l’adresse est inconnue, sans proposer de réessayer', async () => {
    const { page } = await open(() => Promise.reject(new ApiError('release.not_found', 404)));
    expect(page.textContent).toContain('Avis introuvable');
    expect(page.textContent).not.toContain('Réessayer');
    expect(robots()).toBe('noindex');
  });

  it("ne demande pas d'oublier la page pendant une panne", async () => {
    const { page } = await open(() => Promise.reject(new ApiError('network', 0)));
    expect(page.textContent).toContain('Réessayer');
    expect(robots()).toBeUndefined();
  });
});
