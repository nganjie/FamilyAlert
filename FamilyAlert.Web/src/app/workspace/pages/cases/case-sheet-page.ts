import { Location } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, CanDeactivateFn, NavigationCancel, Router } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { Autosave } from '../../../shared/autosave';
import { Sex, SEX_LABELS } from '../../../shared/person';
import { ToastService } from '../../../shared/toast-service';
import {
  DictionaryField,
  FAMILY_LABELS,
  FAMILY_TONES,
  FIELD_LABELS,
} from '../../data-access/case-types';
import {
  CaseDetail,
  CaseProblem,
  CaseSheetType,
  Circumstance,
  CIRCUMSTANCE_LABELS,
  CIRCUMSTANCES,
  InformationSource,
  INTERNAL_FIELDS,
  isLocked,
  PersonInfo,
  problemText,
  SaveCaseRequest,
  SOURCE_LABELS,
} from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { ToDoService } from '../../data-access/to-do-service';

const MAX_AGE = 120;
const AGE = [Validators.min(0), Validators.max(MAX_AGE), Validators.pattern(/^\d+$/)];

/** Quitter la fiche enregistre ; si c'est impossible, la personne choisit. */
export const leaveSheetGuard: CanDeactivateFn<CaseSheetPage> = (page) => page.canLeave();

/** Fiche d'un cas : choix du type, saisie enregistrée au fil de l'eau, avis en direct, envoi. */
@Component({
  selector: 'fa-case-sheet-page',
  standalone: false,
  templateUrl: './case-sheet-page.html',
  styleUrl: './case-sheet-page.scss',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseSheetPage {
  private readonly api = inject(CasesApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);
  private readonly routeId = inject(ActivatedRoute).snapshot.paramMap.get('id');
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly fieldLabels = FIELD_LABELS;
  protected readonly familyLabels = FAMILY_LABELS;
  protected readonly familyTones = FAMILY_TONES;
  protected readonly circumstanceLabels = CIRCUMSTANCE_LABELS;
  protected readonly circumstances = CIRCUMSTANCES;
  protected readonly sexes = Object.entries(SEX_LABELS);
  protected readonly sources = Object.entries(SOURCE_LABELS);
  protected readonly problemText = problemText;

  protected readonly loading = new Task<CaseSheetType[]>();
  protected readonly submitting = new Task();
  protected readonly type = signal<CaseSheetType | null>(null);
  protected readonly detail = signal<CaseDetail | null>(null);
  protected readonly isChoosing = signal(false);
  protected readonly isAdjusting = signal(false);
  /** Réponse attendue à « Quitter sans enregistrer ? ». */
  protected readonly leaving = signal<((canLeave: boolean) => void) | null>(null);
  protected readonly autosave = new Autosave(() => this.save());

  private readonly newId = crypto.randomUUID();
  /** Demande restée sans réponse : elle a peut-être abouti. Renvoyée telle quelle, elle n'a pas de second effet. */
  private unanswered: { id: string | null; request: SaveCaseRequest } | null = null;

  protected readonly form = this.builder.group({
    full_name: '',
    nickname: '',
    sex: '' as Sex | '',
    age_from: [null as number | null, AGE],
    age_to: [null as number | null, AGE],
    is_age_estimated: false,
    birth_date: '',
    origin: '',
    admission_date: '',
    care_end_date: '',
    death_or_deposit_date: '',
    is_deposit: false,
    disposition_deadline: '',
    circumstance: '' as Circumstance | '',
    descriptive_signs: '',
    companion_present: null as boolean | null,
    depositing_authority: '',
    origin_service: '',
    information_source: '' as InformationSource | '',
    internal_notes: '',
  });
  protected readonly textForm = this.builder.group({
    title: ['', [Validators.required, Validators.maxLength(150)]],
    body: ['', [Validators.required, Validators.maxLength(2000)]],
  });

  protected readonly families = computed(() =>
    (['living', 'deceased'] as const)
      .map((family) => ({
        family,
        types: (this.loading.value() ?? []).filter((t) => t.family === family),
      }))
      .filter((group) => group.types.length > 0),
  );
  protected readonly groups = computed(() => {
    const fields = this.type()?.fields ?? [];
    return [
      { isInternal: false, fields: fields.filter((f) => !INTERNAL_FIELDS.has(f)) },
      { isInternal: true, fields: fields.filter((f) => INTERNAL_FIELDS.has(f)) },
    ].filter((group) => group.fields.length > 0);
  });
  protected readonly canChangeType = computed(() => !this.detail()?.versions.length);
  protected readonly canSubmit = computed(() => this.auth.can('submit_releases'));
  protected readonly canAdjust = computed(() => {
    const detail = this.detail();
    return detail !== null && !detail.problems.some((p) => p.kind === 'missing_field');
  });
  protected readonly isReady = computed(() => {
    const detail = this.detail();
    return detail !== null && detail.problems.length === 0 && !detail.is_unchanged;
  });

  constructor() {
    const edited = () => {
      const isValid = this.form.valid && (!this.isAdjusting() || this.textForm.valid);
      if (!isValid) {
        this.form.markAllAsTouched();
        this.textForm.markAllAsTouched();
      }

      this.autosave.touch(isValid);
    };
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(edited);
    this.textForm.valueChanges.pipe(takeUntilDestroyed()).subscribe(edited);
    // Rester sur la fiche remet l'adresse connue du routeur, celle d'avant la création.
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationCancel) {
        this.showAddress();
      }
    });
    inject(DestroyRef).onDestroy(() => this.autosave.stop());
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(async () => {
      const [types, detail] = await Promise.all([
        this.api.types(),
        this.routeId ? this.api.get(this.routeId) : null,
      ]);
      if (detail && isLocked(detail.status)) {
        await this.open(detail.id, true);
      } else if (detail) {
        this.fill(detail);
      }

      return types;
    });
  }

  protected choose(type: CaseSheetType): void {
    const isChanged = this.detail() !== null && this.type()?.id !== type.id;
    this.type.set(type);
    this.isChoosing.set(false);
    window.scrollTo({ top: 0 });
    if (isChanged) {
      this.autosave.touch();
    }
  }

  /** Problème d'un champ rempli. Ce qui manque ou touche au texte n'est que dans la liste, avec l'avis. */
  protected problemOf(field: DictionaryField): CaseProblem | undefined {
    return this.detail()?.problems.find(
      (p) => p.field === field && !['missing_field', 'internal_value'].includes(p.kind),
    );
  }

  protected isRequired(field: DictionaryField): boolean {
    return this.type()!.required_fields.includes(field);
  }

  /** Mène au champ à corriger. */
  protected focus(problem: CaseProblem): void {
    const id = problem.field && problem.kind !== 'internal_value' ? problem.field : 'adjusted-body';
    const target = document.getElementById(id);
    const input = target?.matches('fieldset') ? target.querySelector('input') : target;
    input?.focus();
  }

  protected showNotice(target: HTMLElement): void {
    target.scrollIntoView({ block: 'start' });
    target.focus({ preventScroll: true });
  }

  protected adjust(): void {
    const { title, body } = this.detail()!.preview;
    this.textForm.reset({ title, body }, { emitEvent: false });
    this.isAdjusting.set(true);
  }

  protected restoreText(): void {
    this.isAdjusting.set(false);
    this.autosave.touch(this.form.valid);
  }

  protected async submit(): Promise<void> {
    if (!(await this.autosave.flush()) || !this.isReady()) {
      return;
    }

    const { id, version } = this.detail()!;
    if (await this.submitting.run(async () => void (await this.api.submit(id, version)))) {
      this.toast.show('Avis envoyé pour validation.');
      void this.toDo.refresh();
      await this.open(id);
    }
  }

  protected async finish(): Promise<void> {
    await this.open(this.detail()?.id ?? null);
  }

  protected reload(): void {
    this.autosave.stop();
    window.location.reload();
  }

  async canLeave(): Promise<boolean> {
    if (!this.autosave.hasUnsaved() || !this.auth.me() || (await this.autosave.flush())) {
      return true;
    }

    return new Promise((resolve) => {
      this.leaving.set((canLeave) => {
        this.leaving.set(null);
        resolve(canLeave);
      });
    });
  }

  protected warnBeforeUnload(event: Event): void {
    if (this.autosave.hasUnsaved() && !this.autosave.isBlocked()) {
      event.preventDefault();
    }
  }

  private open(id: string | null, replaceUrl = false): Promise<boolean> {
    return this.router.navigate(['/espace/dossiers', ...(id ? [id] : [])], { replaceUrl });
  }

  private fill(detail: CaseDetail): void {
    const { person, type, preview } = detail;
    this.detail.set(detail);
    this.type.set(type);
    this.isAdjusting.set(detail.is_text_adjusted);
    this.textForm.reset({ title: preview.title, body: preview.body }, { emitEvent: false });
    this.form.reset(
      Object.fromEntries(
        Object.entries(person).map(([key, value]) => [
          key,
          value ?? (typeof this.form.get(key)?.value === 'string' ? '' : null),
        ]),
      ),
      { emitEvent: false },
    );
  }

  private async save(): Promise<void> {
    if (this.unanswered) {
      const { id, request } = this.unanswered;
      await this.send(id, request);
    }

    const detail = this.detail();
    await this.send(detail?.id ?? null, {
      case_type_id: this.type()!.id,
      person: this.person(),
      text: this.isAdjusting() ? this.textForm.getRawValue() : null,
      version: detail?.version ?? 0,
      ...(detail ? {} : { id: this.newId }),
    });
  }

  private async send(id: string | null, request: SaveCaseRequest): Promise<void> {
    this.unanswered = { id, request };
    try {
      const saved = await (id ? this.api.save(id, request) : this.api.create(request));
      this.unanswered = null;
      this.detail.set(saved);
      if (!id) {
        this.showAddress();
      }
    } catch (error) {
      const { status } = ApiError.from(error);
      if (status > 0 && status < 500) {
        this.unanswered = null;
      }

      throw error;
    }
  }

  /** La page reste ouverte après la création : seule son adresse change, pour qu'un rechargement retrouve le dossier. */
  private showAddress(): void {
    const id = this.detail()?.id;
    if (id) {
      this.location.replaceState(`/espace/dossiers/${id}/modifier`);
    }
  }

  private person(): PersonInfo {
    const value = this.form.getRawValue();
    return Object.fromEntries(
      Object.entries(value).map(([key, item]) => [key, item === '' ? null : item]),
    ) as unknown as PersonInfo;
  }
}
