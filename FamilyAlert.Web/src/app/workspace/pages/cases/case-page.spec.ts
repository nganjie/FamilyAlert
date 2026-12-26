import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { stubDialog } from '../../../../testing/dialog';
import { ApiError } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth-service';
import { Permission } from '../../../core/auth/models';
import { ME } from '../../../core/auth/testing';
import { CaseDetail, PersonInfo, Publication, ReleaseVersion } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { WorkspaceModule } from '../../workspace-module';
import { CasePage } from './case-page';

const content = {
  title: 'Titre approuvé',
  body: 'Texte approuvé',
  reference: 'HF-2026-0001',
  establishment_name: 'Hôpital fictif',
  establishment_city: 'Ville',
  establishment_phone: '+237600000000',
};

const VERSION: ReleaseVersion = {
  number: 1,
  status: 'approved',
  content,
  fingerprint: '',
  is_text_adjusted: false,
  submitted_at: '2026-01-01T00:00:00Z',
  submitted_by: 'Autrice fictive',
  decision: {
    decided_at: '2026-01-02T00:00:00Z',
    decided_by: 'Validatrice fictive',
    reason: null,
    comment: null,
    is_self_approved: false,
  },
  publication: null,
  ended_at: null,
  ended_by: null,
};

const PUBLICATION: Publication = {
  published_at: '2026-01-03T00:00:00Z',
  published_by: 'Publicatrice fictive',
  withdrawn_at: null,
  withdrawn_by: null,
  reason: null,
  comment: null,
};

const APPROVED: CaseDetail = {
  id: 'c1',
  reference: 'HF-2026-0001',
  status: 'approved',
  type: { id: 't1', name: 'Type', family: 'living', fields: [], required_fields: [] },
  person: {} as PersonInfo,
  preview: content,
  problems: [],
  is_text_adjusted: false,
  is_text_outdated: false,
  can_decide: false,
  has_approver: true,
  public_code: null,
  online_version: null,
  is_unchanged: false,
  versions: [VERSION],
  created_at: '2026-01-01T00:00:00Z',
  created_by: null,
  updated_at: '2026-01-01T00:00:00Z',
  version: 1,
};

const ONLINE: CaseDetail = {
  ...APPROVED,
  status: 'published',
  public_code: 'abc234',
  online_version: 1,
  is_unchanged: true,
  versions: [{ ...VERSION, status: 'published', publication: PUBLICATION }],
};

const ALL: Permission[] = [
  'edit_cases',
  'submit_releases',
  'publish_releases',
  'withdraw_publications',
];

describe('CasePage', () => {
  beforeEach(stubDialog);

  async function open(detail: CaseDetail, permissions = ALL) {
    const api = {
      get: vi.fn().mockResolvedValue(detail),
      publish: vi.fn().mockResolvedValue(ONLINE),
      withdraw: vi.fn().mockResolvedValue({
        ...ONLINE,
        status: 'withdrawn',
        online_version: null,
        is_unchanged: false,
      }),
      toDo: vi.fn().mockResolvedValue({}),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([]),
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
    const fixture = TestBed.createComponent(CasePage);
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
    return { api, page, button, click, choose };
  }

  it('publie après confirmation, puis donne le lien public', async () => {
    const { api, page, click } = await open(APPROVED);
    await click('Publier…');
    const dialog = page.querySelector('dialog')!.textContent;
    expect(dialog).toContain('Titre approuvé');
    expect(dialog).toContain('approuvé par Validatrice fictive');
    expect(api.publish).not.toHaveBeenCalled();

    await click("Publier l'avis");

    expect(api.publish).toHaveBeenCalledExactlyOnceWith('c1', 1);
    expect(page.querySelector('dialog')).toBeNull();
    expect(page.querySelector('a[href$="/avis/abc234"]')).not.toBeNull();
    expect(page.textContent).toContain('Avis n° 1 publié');
  });

  it("montre l'avis en ligne quand un collègue l'a publié en premier", async () => {
    const { api, page, button, click } = await open(APPROVED);
    api.publish.mockRejectedValue(new ApiError('case.already_published', 409));
    api.get.mockResolvedValue(ONLINE);
    await click('Publier…');

    await click("Publier l'avis");

    expect(page.querySelector('dialog')).toBeNull();
    expect(page.textContent).toContain("vient d'être publié par quelqu'un d'autre");
    expect(button('Publier…')).toBeUndefined();
  });

  it('cache publication et retrait à qui ne peut pas les faire', async () => {
    const approved = await open(APPROVED, ['read_cases']);
    expect(approved.button('Publier…')).toBeUndefined();
    TestBed.resetTestingModule();
    const online = await open(ONLINE, ['read_cases']);
    expect(online.button("Retirer l'avis…")).toBeUndefined();
  });

  it('retire avec un motif, et une explication pour « Autre »', async () => {
    const { api, page, click, choose } = await open(ONLINE);
    await click("Retirer l'avis…");
    await click("Retirer l'avis");
    const dialog = () => page.querySelector('dialog')!;
    const confirm = async () => {
      dialog().querySelector<HTMLButtonElement>('.btn-danger')!.click();
      await Promise.resolve();
    };
    await confirm();
    await vi.waitFor(() => expect(dialog().textContent).toContain('Choisissez un motif.'));

    choose('Autre');
    await confirm();
    await vi.waitFor(() => expect(dialog().textContent).toContain('Expliquez pourquoi.'));
    expect(api.withdraw).not.toHaveBeenCalled();

    choose("Erreur dans l'avis");
    await confirm();
    await vi.waitFor(() =>
      expect(api.withdraw).toHaveBeenCalledExactlyOnceWith('c1', 1, 'mistake', null),
    );
    await vi.waitFor(() => expect(page.textContent).toContain("n'est plus en ligne depuis"));
  });

  it("n'envoie pas de nouveau un texte déjà en ligne, mais propose de le corriger", async () => {
    const same = await open(ONLINE);
    expect(same.button('Envoyer pour validation')).toBeUndefined();
    expect(same.page.textContent).toContain("Corriger l'avis");

    TestBed.resetTestingModule();
    const changed = await open({ ...ONLINE, is_unchanged: false });
    expect(changed.button('Envoyer pour validation')).toBeDefined();
    expect(changed.page.textContent).toContain('Prochaine version');
    expect(changed.page.textContent).toContain('La fiche a changé');
  });
});
