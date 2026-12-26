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
import { CaseChannels, ChannelPublication } from '../../data-access/channels';
import { ChannelsApi } from '../../data-access/channels-api';
import { Feedback } from '../../data-access/feedbacks';
import { FeedbacksApi } from '../../data-access/feedbacks-api';
import { ToDoService } from '../../data-access/to-do-service';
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
  stage: 'active',
  closure_reasons: ['relatives_found'],
  events: [],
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

const INFO = {
  id: 'f1',
  case: {},
  channel: 'public_form',
  relationship: 'neighbour',
  summary: 'Message fictif',
  follow_up: null,
  status: 'new',
  note: null,
  has_contact: true,
  created_at: '2026-01-05T00:00:00Z',
  created_by: null,
  updated_at: '2026-01-05T00:00:00Z',
  updated_by: null,
  version: 7,
} as unknown as Feedback;

const POSTER: ChannelPublication = {
  id: 'p1',
  version_number: 1,
  channel: 'poster',
  media_name: null,
  state: 'done',
  at: '2026-01-04T00:00:00Z',
  by: 'Publicatrice fictive',
  removal: null,
  removed_at: null,
  is_to_remove: false,
  is_failed: false,
};

const RADIO: ChannelPublication = {
  ...POSTER,
  id: 'p2',
  channel: 'media',
  media_name: 'Radio fictive',
};

const MEDIA = [
  { id: 'm1', name: 'Radio fictive', is_served: false },
  { id: 'm2', name: 'Journal fictif', is_served: false },
];

describe('CasePage', () => {
  beforeEach(stubDialog);

  async function open(
    detail: CaseDetail,
    permissions = ALL,
    received: Feedback[] = [],
    channels: Omit<CaseChannels, 'audience'> = { publications: [], media: [] },
    quiet: { id: string }[] = [],
  ) {
    const api = {
      get: vi.fn().mockResolvedValue(detail),
      publish: vi.fn().mockResolvedValue(ONLINE),
      withdraw: vi.fn().mockResolvedValue({
        ...ONLINE,
        status: 'withdrawn',
        online_version: null,
        is_unchanged: false,
      }),
      close: vi.fn(),
      suspend: vi.fn(),
      resume: vi.fn(),
      toDo: vi.fn().mockResolvedValue({ quiet: { total: quiet.length, cases: quiet } }),
      confirmCurrent: vi.fn().mockResolvedValue(undefined),
    };
    const channelsApi = {
      get: vi.fn().mockResolvedValue({ audience: { views: 3, shares: 1 }, ...channels }),
      confirm: vi.fn(),
      sendToMedia: vi.fn(),
      stopMedia: vi.fn(),
      retry: vi.fn(),
      remove: vi.fn(),
    };
    const feedbacks = {
      list: vi.fn().mockResolvedValue(received),
      handle: vi.fn().mockResolvedValue(received[0]),
      contact: vi.fn().mockResolvedValue({ name: 'Visiteur fictif', phone: '+237600000002' }),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([]),
        { provide: CasesApi, useValue: api },
        { provide: ChannelsApi, useValue: channelsApi },
        { provide: FeedbacksApi, useValue: feedbacks },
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
    await TestBed.inject(ToDoService).refresh();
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
    return { api, channelsApi, feedbacks, page, button, click, choose };
  }

  it('propose de confirmer un avis sans nouvelle, puis relit le dossier et la liste', async () => {
    const { api, page, click } = await open(ONLINE, ALL, [], undefined, [{ id: 'c1' }]);
    expect(page.textContent).toContain('Aucune nouvelle depuis un moment');
    expect(page.textContent.replace(/\s+/g, ' ')).toContain('3 consultations, 1 partage');
    api.toDo.mockResolvedValue({ quiet: { total: 0, cases: [] } });
    await click("Toujours d'actualité");
    expect(api.confirmCurrent).toHaveBeenCalledExactlyOnceWith('c1');
    expect(api.get).toHaveBeenCalledTimes(2);
    expect(page.textContent).not.toContain('Aucune nouvelle depuis un moment');
  });

  it('publie après confirmation, puis donne le lien public', async () => {
    const { api, page, click } = await open(APPROVED);
    await click('Publier…');
    const dialog = page.querySelector('dialog')!.textContent;
    expect(dialog).toContain('Titre approuvé');
    expect(dialog).toContain('approuvé par Validatrice fictive');
    expect(api.publish).not.toHaveBeenCalled();

    await click("Publier l'avis");

    expect(api.publish).toHaveBeenCalledExactlyOnceWith('c1', 1, false);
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

  it('clôture avec un motif du type de cas, et prévient des informations à traiter', async () => {
    const closed: CaseDetail = {
      ...ONLINE,
      status: 'withdrawn',
      online_version: null,
      stage: 'closed',
      events: [
        {
          kind: 'closed',
          at: '2026-01-06T00:00:00Z',
          by: 'Autrice fictive',
          reason: 'relatives_found',
          comment: null,
        },
      ],
    };
    const { api, page, button, click, choose } = await open(
      ONLINE,
      [...ALL, 'close_cases'],
      [INFO],
    );
    api.close.mockResolvedValue(closed);
    await click('Clôturer…');
    expect(page.querySelector('dialog')!.textContent).toContain('reste à traiter');
    await click('Clôturer le dossier');
    expect(page.querySelector('dialog')!.textContent).toContain('Choisissez un motif.');
    choose('Autre motif');
    await click('Clôturer le dossier');
    expect(page.querySelector('dialog')!.textContent).toContain('Expliquez pourquoi.');
    expect(api.close).not.toHaveBeenCalled();

    choose('Des proches se sont manifestés');
    await click('Clôturer le dossier');

    expect(api.close).toHaveBeenCalledExactlyOnceWith('c1', 'relatives_found', null);
    expect(page.querySelector('dialog')).toBeNull();
    expect(page.textContent).toContain('Dossier clôturé');
    expect(page.querySelector('.history li')!.textContent).toContain('Dossier clôturé');
    expect(button('Rouvrir…')).toBeDefined();
    expect(button('Modifier la fiche')).toBeUndefined();
  });

  it("suspend avec une explication, et ne dit plus que l'avis est visible", async () => {
    const { api, page, click } = await open(ONLINE, [...ALL, 'close_cases']);
    api.suspend.mockResolvedValue({
      ...ONLINE,
      stage: 'suspended',
      events: [
        {
          kind: 'suspended',
          at: '2026-01-06T00:00:00Z',
          by: null,
          reason: null,
          comment: 'Raison',
        },
      ],
    });
    await click('Suspendre…');
    await click('Suspendre le dossier');
    expect(api.suspend).not.toHaveBeenCalled();
    const comment = page.querySelector<HTMLTextAreaElement>('#stage-comment')!;
    comment.value = ' Raison ';
    comment.dispatchEvent(new Event('input'));
    await click('Suspendre le dossier');

    expect(api.suspend).toHaveBeenCalledExactlyOnceWith('c1', 'Raison');
    expect(page.textContent).toContain("Le public ne voit plus l'avis.");
    expect(page.textContent).not.toContain("Le public voit l'avis");
  });

  it("propose la clôture après une information concluante, sans l'imposer", async () => {
    const conclusive: Feedback = { ...INFO, status: 'conclusive' };
    const allowed = await open(ONLINE, [...ALL, 'close_cases'], [conclusive]);
    expect(allowed.page.textContent).toContain('Une information est concluante');
    expect(allowed.api.close).not.toHaveBeenCalled();
    TestBed.resetTestingModule();
    const reader = await open(ONLINE, ['read_cases'], [conclusive]);
    expect(reader.page.textContent).not.toContain('Une information est concluante');
    expect(reader.button('Clôturer…')).toBeUndefined();
  });

  it('montre les coordonnées seulement à la demande, et enregistre la suite', async () => {
    const can: Permission[] = ['record_feedback', 'view_caller_contacts'];
    const { feedbacks, page, click } = await open(ONLINE, can, [INFO]);
    expect(page.textContent).toContain('Message fictif');
    expect(feedbacks.contact).not.toHaveBeenCalled();
    await click('Voir les coordonnées');
    expect(page.querySelector('a[href="tel:+237600000002"]')).not.toBeNull();

    await click('Traiter…');
    [...page.querySelectorAll('label')]
      .find((l) => l.textContent.trim().startsWith('Non concluant'))!
      .click();
    await click('Enregistrer');

    expect(feedbacks.handle).toHaveBeenCalledExactlyOnceWith('f1', {
      status: 'inconclusive',
      follow_up: 'call_back',
      note: null,
      version: 7,
    });
    expect(feedbacks.list).toHaveBeenCalledTimes(2);
    TestBed.resetTestingModule();
    const reader = await open(ONLINE, ['read_cases'], [INFO]);
    expect(reader.button('Voir les coordonnées')).toBeUndefined();
    expect(reader.button('Traiter…')).toBeUndefined();
  });

  it('publie et envoie aux médias, sauf si la case est décochée', async () => {
    const { api, page, click } = await open(APPROVED, ALL, [], {
      publications: [],
      media: MEDIA,
    });
    await click('Publier…');
    expect(page.querySelector('dialog')!.textContent).toContain('Radio fictive, Journal fictif');
    await click("Publier l'avis");
    expect(api.publish).toHaveBeenLastCalledWith('c1', 1, true);

    TestBed.resetTestingModule();
    const other = await open(APPROVED, ALL, [], { publications: [], media: MEDIA });
    await other.click('Publier…');
    other.page.querySelector<HTMLInputElement>('dialog input[type="checkbox"]')!.click();
    await other.click("Publier l'avis");
    expect(other.api.publish).toHaveBeenLastCalledWith('c1', 1, false);
  });

  it('note un affichage et un partage seulement après confirmation', async () => {
    const { channelsApi, page, button, click } = await open(ONLINE);
    const link = page.querySelector<HTMLAnchorElement>('a[href^="https://wa.me/"]')!;
    const text = new URL(link.href).searchParams.get('text')!;
    expect(text).toContain('Titre approuvé');
    expect(text).toContain('Texte approuvé');
    expect(text).toContain('+237 6 00 00 00 00');
    expect(text).toContain('/avis/abc234');
    expect(channelsApi.confirm).not.toHaveBeenCalled();

    channelsApi.confirm.mockResolvedValue({ publications: [POSTER], media: [] });
    await click("C'est affiché");

    expect(channelsApi.confirm).toHaveBeenCalledExactlyOnceWith('c1', 'poster');
    expect(page.textContent).toMatch(/Affichée le 4 .* par Publicatrice fictive/);
    expect(button("C'est affiché")).toBeUndefined();
    expect(button("C'est partagé")).toBeDefined();
  });

  it('envoie aux médias choisis, puis propose de réessayer un échec', async () => {
    const { channelsApi, page, button, click, choose } = await open(ONLINE, ALL, [], {
      publications: [],
      media: MEDIA,
    });
    expect(button('Envoyer par e-mail')!.disabled).toBe(true);
    const failed = { ...RADIO, state: 'failed' as const, is_failed: true };
    channelsApi.sendToMedia.mockResolvedValue({
      publications: [failed],
      media: [{ ...MEDIA[0], is_served: true }, MEDIA[1]],
    });
    choose('Radio fictive');
    await vi.waitFor(() => expect(button('Envoyer par e-mail')!.disabled).toBe(false));
    await click('Envoyer par e-mail');
    expect(channelsApi.sendToMedia).toHaveBeenCalledExactlyOnceWith('c1', ['m1']);
    expect(page.textContent).toContain('Non envoyé');

    channelsApi.retry.mockResolvedValue({ publications: [RADIO], media: [] });
    await click('Réessayer');
    expect(channelsApi.retry).toHaveBeenCalledExactlyOnceWith('c1', 'p2');
    expect(button('Réessayer')).toBeUndefined();
  });

  it("liste ce qui reste à retirer d'un dossier clôturé", async () => {
    const closed: CaseDetail = {
      ...ONLINE,
      status: 'withdrawn',
      online_version: null,
      stage: 'closed',
    };
    const toRemove = [POSTER, RADIO].map((p) => ({ ...p, is_to_remove: true }));
    const { channelsApi, page, button, click } = await open(closed, ALL, [], {
      publications: toRemove,
      media: [],
    });
    expect(page.textContent).toContain('il circule encore');
    expect(button("Télécharger l'affiche")).toBeUndefined();

    channelsApi.stopMedia.mockResolvedValue({
      publications: [toRemove[0], { ...toRemove[1], removal: 'pending' }],
      media: [],
    });
    await click('Prévenir les médias');
    expect(page.textContent).toContain("consigne en cours d'envoi");
    expect(button('Prévenir les médias')).toBeUndefined();

    channelsApi.remove.mockResolvedValue({
      publications: [
        { ...POSTER, removal: 'done', removed_at: '2026-01-07T00:00:00Z' },
        { ...RADIO, removal: 'done', removed_at: '2026-01-07T00:00:00Z' },
      ],
      media: [],
    });
    await click("C'est retiré");
    expect(channelsApi.remove).toHaveBeenCalledExactlyOnceWith('c1', 'p1');
    expect(page.textContent).toContain('Voir les retraits (2)');
    expect(page.textContent).not.toContain('il circule encore');
  });

  it('laisse télécharger sans permettre de diffuser à qui ne peut pas publier', async () => {
    const { button, page } = await open(ONLINE, ['read_cases']);
    expect(button("Télécharger l'affiche")).toBeDefined();
    expect(button("C'est affiché")).toBeUndefined();
    expect(page.querySelector('a[href^="https://wa.me/"]')).toBeNull();
  });
});
