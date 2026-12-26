import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { stubDialog } from '../../../../testing/dialog';
import { ApiError } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth-service';
import { Permission } from '../../../core/auth/models';
import { ME } from '../../../core/auth/testing';
import { CaseDetail, Decision, PersonInfo } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { WorkspaceModule } from '../../workspace-module';
import { ReviewPage } from './review-page';

const content = {
  title: 'Titre envoyé',
  body: 'Texte envoyé',
  reference: 'HF-2026-0001',
  establishment_name: 'Hôpital fictif',
  establishment_city: 'Ville',
  establishment_phone: '+237600000000',
};

const PENDING: CaseDetail = {
  id: 'c1',
  reference: 'HF-2026-0001',
  status: 'pending_approval',
  type: {
    id: 't1',
    name: 'Patient non identifié',
    family: 'living',
    fields: [],
    required_fields: [],
  },
  person: { internal_notes: 'Note fictive' } as PersonInfo,
  preview: { ...content, title: 'Titre recomposé' },
  problems: [],
  is_text_adjusted: false,
  is_text_outdated: false,
  can_decide: true,
  has_approver: true,
  public_code: null,
  online_version: null,
  is_unchanged: false,
  stage: 'active',
  closure_reasons: ['relatives_found'],
  events: [],
  versions: [
    {
      number: 3,
      status: 'pending_approval',
      content,
      fingerprint: '',
      is_text_adjusted: true,
      submitted_at: '2026-01-01T00:00:00Z',
      submitted_by: 'Autrice fictive',
      decision: null,
      publication: null,
      ended_at: null,
      ended_by: null,
    },
  ],
  created_at: '2026-01-01T00:00:00Z',
  created_by: null,
  updated_at: '2026-01-01T00:00:00Z',
  version: 1,
};

const DECISION: Decision = {
  decided_at: '2026-01-02T00:00:00Z',
  decided_by: 'Collègue fictif',
  reason: null,
  comment: null,
  is_self_approved: false,
};

describe('ReviewPage', () => {
  beforeEach(stubDialog);

  async function open(detail = PENDING, permissions: Permission[] = ['approve_releases']) {
    const api = {
      get: vi.fn().mockResolvedValue(detail),
      approve: vi.fn().mockResolvedValue(detail),
      returnForCorrection: vi.fn().mockResolvedValue(detail),
      toDo: vi.fn().mockResolvedValue({}),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        { provide: CasesApi, useValue: api },
        {
          provide: AuthService,
          useValue: { me: signal(ME), can: (p: Permission) => permissions.includes(p) },
        },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'c1' }) } },
        },
      ],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ReviewPage);
    const page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const button = (text: string) =>
      [...page.querySelectorAll('button')].find((b) => b.textContent.includes(text));
    const click = async (text: string) => {
      button(text)!.click();
      await fixture.whenStable();
    };
    const choose = (reason: string) =>
      [...page.querySelectorAll('label')].find((l) => l.textContent.trim() === reason)!.click();
    return { api, page, fixture, button, click, choose, navigate };
  }

  it("montre le texte figé et approuve la version lue, sans la recomposer d'après la fiche", async () => {
    const { api, page, click, navigate } = await open();
    expect(page.querySelector('fa-notice')!.textContent).toContain('Titre envoyé');
    expect(page.textContent).not.toContain('Titre recomposé');
    expect(page.textContent).toContain('modifié à la main');
    expect(page.textContent).toContain('Note fictive');

    await click('Approuver');

    expect(api.approve).toHaveBeenCalledExactlyOnceWith('c1', 3);
    expect(navigate).toHaveBeenCalledWith(['/espace/dossiers', 'c1'], { replaceUrl: true });
    expect(api.toDo).toHaveBeenCalled();
  });

  it('exige un motif, et une explication pour « Autre »', async () => {
    const { api, page, fixture, click, choose } = await open();
    await click('À corriger…');
    await click('Demander la correction');
    expect(page.textContent).toContain('Choisissez un motif.');

    choose('Autre');
    await click('Demander la correction');
    expect(page.querySelector('.field-error')!.textContent).toContain('Expliquez');
    expect(api.returnForCorrection).not.toHaveBeenCalled();

    const comment = page.querySelector('textarea')!;
    comment.value = ' Revoir la date ';
    comment.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    await click('Demander la correction');
    expect(api.returnForCorrection).toHaveBeenCalledWith('c1', 3, 'other', 'Revoir la date');
  });

  it("dit qui a décidé quand un collègue vient de traiter l'avis", async () => {
    const { api, page, button, click, navigate } = await open();
    api.approve.mockRejectedValue(new ApiError('case.already_decided', 409));
    api.get.mockResolvedValue({
      ...PENDING,
      status: 'approved',
      can_decide: false,
      versions: [{ ...PENDING.versions[0], status: 'approved', decision: DECISION }],
    });

    await click('Approuver');

    expect(page.textContent).toContain('Déjà traité par Collègue fictif');
    expect(button('Approuver')).toBeUndefined();
    expect(navigate).not.toHaveBeenCalled();
  });

  it('garde les boutons et le message après une panne', async () => {
    const { api, page, button, click, navigate } = await open();
    api.approve.mockRejectedValue(new ApiError('network', 0));

    await click('Approuver');

    expect(page.textContent).toContain('Le service ne répond pas');
    expect(button('Approuver')!.disabled).toBe(false);
    expect(navigate).not.toHaveBeenCalled();
  });

  it("explique pourquoi l'auteur ou un simple lecteur ne peut pas décider", async () => {
    const own = await open({ ...PENDING, can_decide: false });
    expect(own.page.textContent).toContain('une autre personne doit le valider');
    expect(own.button('Approuver')).toBeUndefined();

    TestBed.resetTestingModule();
    const reader = await open({ ...PENDING, can_decide: false }, ['read_cases']);
    expect(reader.page.textContent).toContain('Votre rôle ne permet pas');
  });
});
