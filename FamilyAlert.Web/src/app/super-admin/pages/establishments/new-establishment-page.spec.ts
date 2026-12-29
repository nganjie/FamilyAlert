import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { EstablishmentsApi } from '../../data-access/establishments-api';
import { SuperAdminModule } from '../../super-admin-module';
import { NewEstablishmentPage } from './new-establishment-page';

const VALUES: Record<string, string> = {
  name: 'Clinique fictive',
  type: 'private_hospital',
  region: 'littoral',
  city: 'Ville fictive',
  phone: '600000000',
  email: 'clinique@exemple.test',
  'applicant-name': 'Personne Fictive',
  'applicant-phone': '600000001',
  'applicant-email': 'personne@exemple.test',
};

describe("ajout d'un établissement par le superadmin", () => {
  const create = vi.fn();

  async function open() {
    create.mockReset();
    TestBed.configureTestingModule({
      imports: [SuperAdminModule],
      providers: [provideRouter([]), { provide: EstablishmentsApi, useValue: { create } }],
    });
    const fixture = TestBed.createComponent(NewEstablishmentPage);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;
    const submit = async () => {
      page.querySelector('form')!.dispatchEvent(new Event('submit'));
      await fixture.whenStable();
    };
    const fill = async () => {
      for (const [id, value] of Object.entries(VALUES)) {
        const input = page.querySelector<HTMLInputElement>(`#${id}`)!;
        input.value = value;
        input.dispatchEvent(new Event(input.tagName === 'SELECT' ? 'change' : 'input'));
      }
      page.querySelector<HTMLInputElement>('input[type=checkbox]')!.click();
      await fixture.whenStable();
    };
    return { page, submit, fill };
  }

  it("n'envoie rien tant que le formulaire est incomplet", async () => {
    const { page, submit } = await open();
    expect(page.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);
    await submit();
    expect(create).not.toHaveBeenCalled();
  });

  it("montre le lien d'activation du responsable", async () => {
    const { page, submit, fill } = await open();
    create.mockResolvedValue({
      id: 'e1',
      activation: { account_id: 'c1', activation_link: 'https://site.test/a#b', email_sent: false },
    });
    await fill();
    await submit();

    expect(create).toHaveBeenCalledWith(
      expect.objectContaining({
        name: 'Clinique fictive',
        applicant_email: VALUES['applicant-email'],
      }),
    );
    expect(page.textContent).toContain('« Clinique fictive » est actif.');
    expect(page.querySelector<HTMLInputElement>('fa-activation-link input')!.value).toBe(
      'https://site.test/a#b',
    );
  });

  it('garde la saisie si le serveur refuse', async () => {
    const { page, submit, fill } = await open();
    create.mockRejectedValue(new ApiError('account.email_unavailable', 409));
    await fill();
    await submit();
    expect(page.querySelector('fa-error')).not.toBeNull();
    expect(page.querySelector<HTMLInputElement>('#name')!.value).toBe('Clinique fictive');
  });
});
