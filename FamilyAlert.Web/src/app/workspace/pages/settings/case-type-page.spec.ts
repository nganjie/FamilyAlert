import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { CaseTypeDto } from '../../data-access/case-types';
import { CaseTypesApi } from '../../data-access/case-types-api';
import { WorkspaceModule } from '../../workspace-module';
import { CaseTypePage } from './case-type-page';

const TYPE: CaseTypeDto = {
  id: 't1',
  name: 'Patient non identifié',
  family: 'living',
  is_active: true,
  fields: ['sex', 'age'],
  required_fields: ['sex'],
  closure_reasons: ['other'],
  title: 'Avis',
  body: 'Bonjour',
  default_title: 'Avis',
  default_body: "Texte d'origine",
  version: 7,
};

describe('CaseTypePage', () => {
  async function open() {
    const api = {
      list: vi.fn().mockResolvedValue({ case_types: [TYPE], missing_from_catalog: 0 }),
      dictionary: vi.fn().mockResolvedValue({
        fields: [
          { field: 'sex', is_publishable: true, families: ['living'], tokens: ['personne'] },
          { field: 'age', is_publishable: true, families: ['living'], tokens: ['age'] },
          { field: 'delai', is_publishable: true, families: ['deceased'], tokens: ['delai'] },
          { field: 'internal_notes', is_publishable: false, families: ['living'], tokens: [] },
        ],
        closure_reasons: [{ reason: 'other', families: ['living', 'deceased'] }],
      }),
      preview: vi.fn().mockResolvedValue({
        complete: { title: 'Avis', body: 'Une femme' },
        minimal: { title: 'Avis', body: 'Une personne' },
        problems: [{ kind: 'unknown_token', text: '{x}' }],
      }),
      update: vi.fn().mockResolvedValue(undefined),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        { provide: CaseTypesApi, useValue: api },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 't1' }) } },
        },
      ],
    });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(CaseTypePage);
    const page = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
    await vi.waitFor(() => expect(api.preview).toHaveBeenCalled());
    await fixture.whenStable();
    const labelled = (selector: string, text: string) =>
      [...page.querySelectorAll<HTMLElement>(selector)].find((e) => e.textContent.includes(text))!;
    const box = (text: string) => labelled('label', text).querySelector('input')!;
    return { api, fixture, page, labelled, box };
  }

  it("montre l'aperçu, ses problèmes et les seuls champs de la famille", async () => {
    const { fixture, page, box, labelled } = await open();

    expect(page.querySelector('.release')!.textContent).toBe('Une femme');
    expect(page.textContent).toContain("{x} n'existe pas.");
    expect(page.textContent).not.toContain('Date limite');
    expect(labelled('label', 'Notes internes').textContent).toContain('jamais publié');

    box('Minimale').click();
    await fixture.whenStable();
    expect(page.querySelector('.release')!.textContent).toBe('Une personne');
  });

  it('insère une information au curseur, entre crochets si elle peut manquer', async () => {
    const { fixture, page, labelled } = await open();
    const body = page.querySelector('textarea')!;

    body.setSelectionRange(7, 7);
    labelled('.tokens button', 'Âge').click();
    expect(body.value).toBe('Bonjour[ {age}]');
    body.setSelectionRange(14, 14);
    labelled('.tokens button', 'un homme').click();
    await fixture.whenStable();
    expect(body.value).toBe('Bonjour[ {age}{personne}]');
  });

  it("retire l'obligation avec le champ, puis enregistre la version lue", async () => {
    const { api, fixture, page, box, labelled } = await open();

    box('Obligatoire : Sexe').click();
    box('Sexe').click();
    await fixture.whenStable();
    expect(labelled('.tokens button', 'un homme')).toBeUndefined();
    labelled('button', "Reprendre le texte d'origine").click();
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(api.update).toHaveBeenCalledWith('t1', {
      name: 'Patient non identifié',
      is_active: true,
      fields: ['age'],
      required_fields: [],
      closure_reasons: ['other'],
      title: 'Avis',
      body: "Texte d'origine",
      version: 7,
    });
    expect(TestBed.inject(Router).navigate).toHaveBeenCalled();
  });
});
