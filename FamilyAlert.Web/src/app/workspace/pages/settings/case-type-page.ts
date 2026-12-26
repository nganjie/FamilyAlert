import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Task } from '../../../core/api/task';
import { readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import {
  CaseDictionaryDto,
  CaseTypeDto,
  ClosureReason,
  DictionaryField,
  FAMILY_LABELS,
  FIELD_LABELS,
  problemText,
  REASON_LABELS,
  ReleasePreviewDto,
  TOKEN_LABELS,
} from '../../data-access/case-types';
import { CaseTypesApi } from '../../data-access/case-types-api';

const PREVIEW_DELAY_MS = 400;

@Component({
  selector: 'fa-case-type-page',
  standalone: false,
  templateUrl: './case-type-page.html',
  styleUrl: './case-type-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseTypePage {
  private readonly api = inject(CaseTypesApi);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly bodyInput = viewChild<ElementRef<HTMLTextAreaElement>>('bodyInput');

  protected readonly familyLabels = FAMILY_LABELS;
  protected readonly fieldLabels = FIELD_LABELS;
  protected readonly reasonLabels = REASON_LABELS;
  protected readonly tokenLabels = TOKEN_LABELS;
  protected readonly problemText = problemText;

  protected readonly loading = new Task<{ type: CaseTypeDto; dictionary: CaseDictionaryDto }>();
  protected readonly saving = new Task();
  protected readonly previewing = new Task<ReleasePreviewDto>();
  protected readonly fields = signal<ReadonlySet<DictionaryField>>(new Set());
  protected readonly required = signal<ReadonlySet<DictionaryField>>(new Set());
  protected readonly reasons = signal<ReadonlySet<ClosureReason>>(new Set());
  protected readonly sheet = signal<'complete' | 'minimal'>('complete');

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
    isActive: [true],
    title: ['', [Validators.required, Validators.maxLength(150)]],
    body: ['', [Validators.required, Validators.maxLength(2000)]],
  });
  private readonly text = toSignal(this.form.valueChanges);

  protected readonly fieldOptions = computed(() => {
    const { type, dictionary } = this.loading.value()!;
    return dictionary.fields.filter((f) => f.families.includes(type.family));
  });
  protected readonly reasonOptions = computed(() => {
    const { type, dictionary } = this.loading.value()!;
    return dictionary.closure_reasons.filter((r) => r.families.includes(type.family));
  });
  /** Informations que l'avis peut contenir : celles de la fiche, jamais une information interne. */
  protected readonly tokens = computed(() =>
    this.fieldOptions()
      .filter((f) => this.fields().has(f.field))
      .flatMap((f) => f.tokens.map((token) => ({ token, field: f.field }))),
  );
  protected readonly isOriginalText = computed(() => {
    const type = this.loading.value()?.type;
    const text = this.text();
    return text?.title === type?.default_title && text?.body === type?.default_body;
  });

  constructor() {
    let timer: ReturnType<typeof setTimeout> | undefined;
    effect(() => {
      const type = this.loading.value()?.type;
      const { title = '', body = '' } = this.text() ?? {};
      const fields = [...this.fields()];
      const required = [...this.required()];
      clearTimeout(timer);
      if (type) {
        timer = setTimeout(
          () => {
            const { family } = type;
            void this.previewing.run(() =>
              this.api.preview({ family, fields, required_fields: required, title, body }),
            );
          },
          this.previewing.value() ? PREVIEW_DELAY_MS : 0,
        );
      }
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(timer));
    void this.load();
  }

  protected async load(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id');
    const isLoaded = await this.loading.run(async () => {
      const [list, dictionary] = await Promise.all([this.api.list(), this.api.dictionary()]);
      const type = list.case_types.find((t) => t.id === id);
      if (!type) {
        await this.close();
        throw new Error('Type de cas introuvable.');
      }

      return { type, dictionary };
    });
    if (isLoaded) {
      const { type } = this.loading.value()!;
      this.fields.set(new Set(type.fields));
      this.required.set(new Set(type.required_fields));
      this.reasons.set(new Set(type.closure_reasons));
      this.form.reset({
        name: type.name,
        isActive: type.is_active,
        title: type.title,
        body: type.body,
      });
    }
  }

  protected toggleField(field: DictionaryField, isChosen: boolean): void {
    this.fields.update((set) => withItem(set, field, isChosen));
    if (!isChosen) {
      this.toggleRequired(field, false);
    }
  }

  protected toggleRequired(field: DictionaryField, isChosen: boolean): void {
    this.required.update((set) => withItem(set, field, isChosen));
  }

  protected toggleReason(reason: ClosureReason, isChosen: boolean): void {
    this.reasons.update((set) => withItem(set, reason, isChosen));
  }

  /** Écrit l'information à l'endroit du curseur, entre crochets si elle peut manquer. */
  protected insert(token: string, field: DictionaryField): void {
    const input = this.bodyInput()!.nativeElement;
    const before = input.value.slice(0, input.selectionStart);
    const isInBrackets = before.lastIndexOf('[') > before.lastIndexOf(']');
    const canBeMissing = field !== 'sex' && !this.required().has(field);
    const text = canBeMissing && !isInBrackets ? `[ {${token}}]` : `{${token}}`;
    input.setRangeText(text, input.selectionStart, input.selectionEnd, 'end');
    input.dispatchEvent(new Event('input'));
    input.focus();
  }

  protected restoreText(): void {
    const { default_title: title, default_body: body } = this.loading.value()!.type;
    this.form.patchValue({ title, body });
  }

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const { type } = this.loading.value()!;
    const { name, isActive, title, body } = this.form.getRawValue();
    const isSaved = await this.saving.run(() =>
      this.api.update(type.id, {
        name,
        is_active: isActive,
        fields: [...this.fields()],
        required_fields: [...this.required()],
        closure_reasons: [...this.reasons()],
        title,
        body,
        version: type.version,
      }),
    );
    if (isSaved) {
      this.toast.show('Type de cas enregistré.');
      await this.close();
    }
  }

  private close(): Promise<boolean> {
    return this.router.navigate(['..'], { relativeTo: this.route });
  }
}

function withItem<T>(set: ReadonlySet<T>, item: T, isIncluded: boolean): ReadonlySet<T> {
  const next = new Set(set);
  if (isIncluded) {
    next.add(item);
  } else {
    next.delete(item);
  }

  return next;
}
