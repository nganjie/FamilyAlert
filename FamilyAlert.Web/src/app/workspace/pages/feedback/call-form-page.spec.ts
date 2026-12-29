import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { CasesApi } from '../../data-access/cases-api';
import { FeedbacksApi } from '../../data-access/feedbacks-api';
import { WorkspaceModule } from '../../workspace-module';
import { CallFormPage } from './call-form-page';

const ITEM = {
  id: 'c1',
  reference: 'HF-2026-0001',
  type_name: 'Type',
  full_name: 'Personne fictive',
};

describe('CallFormPage', () => {
  async function open(dossier?: string) {
    const cases = {
      search: vi.fn().mockResolvedValue({ data: [ITEM] }),
      get: vi.fn().mockResolvedValue({ ...ITEM, person: ITEM }),
      toDo: vi.fn().mockResolvedValue({}),
    };
    const feedbacks = { record: vi.fn() };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([]),
        { provide: CasesApi, useValue: cases },
        { provide: FeedbacksApi, useValue: feedbacks },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(dossier ? { dossier } : {}) } },
        },
      ],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(CallFormPage);
    const page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    const click = async (text: string) => {
      [...page.querySelectorAll('button')].find((b) => b.textContent.includes(text))!.click();
      await fixture.whenStable();
    };
    const fill = (id: string, value: string) => {
      const field = page.querySelector<HTMLInputElement>(`#${id}`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    };
    return { cases, feedbacks, navigate, page, click, fill };
  }

  it('demande le dossier et le résumé avant d’enregistrer', async () => {
    const { feedbacks, page, click } = await open();
    await click('Enregistrer');
    expect(page.textContent).toContain('Choisissez le dossier concerné.');
    expect(page.textContent).toContain('Ce champ est obligatoire.');
    expect(feedbacks.record).not.toHaveBeenCalled();
  });

  it('garde le même identifiant quand on réessaie après une panne', async () => {
    const { feedbacks, navigate, page, click, fill } = await open();
    await click('Personne fictive');
    fill('summary', 'Appel fictif');
    fill('caller-phone', '600000002');
    feedbacks.record.mockRejectedValueOnce(new Error('panne')).mockResolvedValue({});
    await click('Enregistrer');
    expect(navigate).not.toHaveBeenCalled();
    expect(page.querySelector('fa-error')).not.toBeNull();
    await click('Enregistrer');

    const [first, second] = feedbacks.record.mock.calls;
    expect(second).toEqual(first);
    expect(first[0]).toBe('c1');
    expect(first[1]).toMatchObject({
      channel: 'call',
      summary: 'Appel fictif',
      follow_up: 'call_back',
      caller_name: null,
      caller_phone: '600000002',
    });
    expect(navigate).toHaveBeenCalledWith(['/espace/dossiers', 'c1']);
  });

  it('reprend le dossier depuis lequel on vient', async () => {
    const { cases, page } = await open('c1');
    expect(cases.search).not.toHaveBeenCalled();
    expect(page.querySelector('.chosen')!.textContent).toContain('Personne fictive');
  });
});
