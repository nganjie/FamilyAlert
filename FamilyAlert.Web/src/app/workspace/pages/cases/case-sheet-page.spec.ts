import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { stubDialog } from '../../../../testing/dialog';
import { ApiError } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth-service';
import { ME } from '../../../core/auth/testing';
import { CaseDetail, CaseProblem, CaseSheetType, SaveCaseRequest } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { WorkspaceModule } from '../../workspace-module';
import { CaseSheetPage } from './case-sheet-page';

const TYPE: CaseSheetType = {
  id: 't1',
  name: 'Patient non identifié',
  family: 'living',
  fields: ['sex', 'age', 'origin', 'internal_notes'],
  required_fields: ['sex'],
};

describe('CaseSheetPage', () => {
  function answer(request: SaveCaseRequest, version: number): CaseDetail {
    const { person, text } = request;
    const problems: CaseProblem[] = person.sex ? [] : [{ kind: 'missing_field', field: 'sex' }];
    if (person.origin === 'inconnu') {
      problems.push({ kind: 'filler_value', field: 'origin' });
    }

    return {
      id: 'c1',
      reference: 'HF-2026-0001',
      status: 'draft',
      type: TYPE,
      person,
      preview: {
        title: text?.title ?? 'Titre automatique',
        body: text?.body ?? `Origine : ${person.origin ?? '…'}`,
        reference: 'HF-2026-0001',
        establishment_name: 'Hôpital fictif',
        establishment_city: 'Ville',
        establishment_phone: '+237600000000',
      },
      problems,
      is_text_adjusted: text !== null,
      is_text_outdated: false,
      can_decide: false,
      has_approver: true,
      public_code: null,
      online_version: null,
      is_unchanged: false,
      stage: 'active',
      closure_reasons: ['relatives_found'],
      events: [],
      versions: [],
      created_at: '2026-01-01T00:00:00Z',
      created_by: null,
      updated_at: '2026-01-01T00:00:00Z',
      version,
    };
  }

  beforeEach(stubDialog);

  async function open() {
    let version = 0;
    const reply = (request: SaveCaseRequest) => Promise.resolve(answer(request, ++version));
    const api = {
      types: vi.fn().mockResolvedValue([TYPE]),
      get: vi.fn(),
      create: vi.fn(reply),
      save: vi.fn((_: string, request: SaveCaseRequest) => reply(request)),
      submit: vi.fn().mockResolvedValue({}),
      toDo: vi.fn().mockResolvedValue({}),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        { provide: CasesApi, useValue: api },
        { provide: AuthService, useValue: { me: signal(ME), can: () => true } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({}) } },
        },
      ],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);
    const fixture = TestBed.createComponent(CaseSheetPage);
    const page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = (text: string) =>
      [...page.querySelectorAll('button')].find((b) => b.textContent.includes(text))!;
    const write = (selector: string, value: string) => {
      const input = page.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    const settle = async () => {
      const canLeave = fixture.componentInstance.canLeave();
      await fixture.whenStable();
      return canLeave;
    };
    button('Patient non identifié').click();
    await fixture.whenStable();
    return { api, fixture, page, button, write, settle, navigate };
  }

  it("n'ouvre le dossier qu'à la première information, puis enregistre la version lue", async () => {
    const { api, page, write, settle } = await open();
    expect(await settle()).toBe(true);
    expect(api.create).not.toHaveBeenCalled();
    expect(page.textContent).toContain('Interne, jamais publié');

    write('#origin', 'Ville fictive');
    await settle();
    write('#origin', 'inconnu');
    await settle();

    expect(api.create).toHaveBeenCalledTimes(1);
    expect(api.create.mock.calls[0][0]).toMatchObject({
      case_type_id: 't1',
      text: null,
      person: { origin: 'Ville fictive', sex: null, internal_notes: null },
    });
    expect(api.save).toHaveBeenCalledWith('c1', expect.objectContaining({ version: 1 }));
    expect(page.querySelector('fa-notice')!.textContent).toContain('Origine : inconnu');
    expect(page.querySelector('.field-error')!.textContent).toContain('laissez le champ vide');
  });

  it('renvoie la même demande après une panne, pour ne pas ouvrir deux dossiers', async () => {
    const { api, page, fixture, button, write, settle } = await open();
    api.create.mockRejectedValueOnce(new ApiError('network', 0));

    write('#origin', 'Première');
    fixture.componentInstance['autosave'].flush();
    await fixture.whenStable();
    expect(page.querySelector('.state')!.textContent).toContain('Pas encore enregistré');
    write('#origin', 'Seconde');
    await settle();

    expect(api.create.mock.calls[1]).toEqual(api.create.mock.calls[0]);
    expect(api.create.mock.calls[0][0].id).toBeTruthy();
    expect(api.save.mock.calls[0][1].person.origin).toBe('Seconde');
    expect(button('Quitter la fiche')).toBeUndefined();
  });

  it("demande confirmation si la dernière saisie n'a pas pu partir", async () => {
    const { fixture, button, write } = await open();
    write('#age-from', '400');
    const canLeave = fixture.componentInstance.canLeave();
    await fixture.whenStable();

    button('Quitter la fiche').click();

    expect(await canLeave).toBe(true);
  });

  it("ajuste le texte, revient à l'automatique, puis envoie la version affichée", async () => {
    const { api, page, fixture, button, write, settle, navigate } = await open();
    write('#origin', 'Ville fictive');
    await settle();
    await fixture.whenStable();
    expect(button('Modifier le texte')).toBeUndefined();
    expect(button('Envoyer pour validation').disabled).toBe(true);

    page.querySelector<HTMLInputElement>('input[type=radio][value=female], #sex input')!.click();
    await settle();
    await fixture.whenStable();
    button('Modifier le texte').click();
    await fixture.whenStable();
    write('#adjusted-title', 'Titre à la main');
    await settle();
    expect(api.save.mock.lastCall![1].text!.title).toBe('Titre à la main');

    button('Reprendre le texte automatique').click();
    await settle();
    expect(api.save.mock.lastCall![1].text).toBeNull();

    await fixture.whenStable();
    button('Envoyer pour validation').click();
    await vi.waitFor(() => expect(api.submit).toHaveBeenCalledWith('c1', 4));
    await fixture.whenStable();
    expect(navigate).toHaveBeenLastCalledWith(['/espace/dossiers', 'c1'], { replaceUrl: false });
  });
});
