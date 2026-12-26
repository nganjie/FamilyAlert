import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { ReleasePageData, ReleasesApi } from '../../data-access/releases-api';
import { PublicModule } from '../../public-module';
import { FeedbackPage } from './feedback-page';

const contact = {
  establishment_name: 'Hôpital fictif',
  establishment_city: 'Ville',
  establishment_phone: '+237600000000',
};
const ONLINE: ReleasePageData = {
  release: {
    content: { ...contact, title: 'Titre', body: 'Texte', reference: 'HF-2026-0001' },
    family: 'living',
    published_at: '2026-01-03T00:00:00Z',
  },
  contact: null,
};

describe('FeedbackPage', () => {
  async function open(data: ReleasePageData) {
    const inform = vi.fn().mockResolvedValue(undefined);
    TestBed.configureTestingModule({
      imports: [PublicModule],
      providers: [
        provideRouter([]),
        { provide: ReleasesApi, useValue: { get: vi.fn().mockResolvedValue(data), inform } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ code: 'abc234' }) } },
        },
      ],
    });
    const fixture = TestBed.createComponent(FeedbackPage);
    const page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const send = async () => {
      page.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
      await fixture.whenStable();
    };
    const fill = () => {
      const values = { message: 'Message fictif', name: 'Visiteur fictif', phone: '600000001' };
      for (const [id, value] of Object.entries(values)) {
        const field = page.querySelector<HTMLInputElement>(`#${id}`)!;
        field.value = value;
        field.dispatchEvent(new Event('input'));
      }
      const select = page.querySelector<HTMLSelectElement>('#relationship')!;
      select.value = 'family';
      select.dispatchEvent(new Event('change'));
    };
    const consent = () => page.querySelector<HTMLInputElement>('input[type=checkbox]')!.click();
    return { inform, page, send, fill, consent };
  }

  it("n'envoie rien sans accord, puis confirme et rappelle le téléphone", async () => {
    const { inform, page, send, fill, consent } = await open(ONLINE);
    fill();
    await send();
    expect(page.textContent).toContain('Votre accord est nécessaire');
    expect(inform).not.toHaveBeenCalled();

    consent();
    await send();

    expect(inform).toHaveBeenCalledExactlyOnceWith('abc234', {
      relationship: 'family',
      message: 'Message fictif',
      name: 'Visiteur fictif',
      phone: '600000001',
      consent: true,
      website: '',
    });
    expect(page.querySelector('[role=status]')!.textContent).toContain('bien reçu');
    expect(page.querySelector('a[href="tel:+237600000000"]')).not.toBeNull();
    expect(page.querySelector('form')).toBeNull();
  });

  it("garde le message et le téléphone si l'avis se ferme pendant la saisie", async () => {
    const { inform, page, send, fill, consent } = await open(ONLINE);
    inform.mockRejectedValue(new ApiError('release.not_online', 409));
    fill();
    consent();
    await send();
    expect(page.textContent).toContain("n'est plus en cours");
    expect(page.querySelector<HTMLTextAreaElement>('#message')!.value).toBe('Message fictif');
    expect(page.querySelector('a[href="tel:+237600000000"]')).not.toBeNull();
  });

  it('ferme le formulaire d’un avis terminé', async () => {
    const { page } = await open({ release: null, contact });
    expect(page.querySelector('form')).toBeNull();
    expect(page.textContent).toContain('le formulaire est fermé');
    expect(page.querySelector('a[href="tel:+237600000000"]')).not.toBeNull();
  });
});
