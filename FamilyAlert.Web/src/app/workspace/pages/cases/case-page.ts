import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { ToastService } from '../../../shared/toast-service';
import { FAMILY_TONES, FIELD_LABELS } from '../../data-access/case-types';
import {
  CaseDetail,
  fieldValue,
  historyOf,
  INTERNAL_FIELDS,
  isLocked,
  personName,
  problemText,
  STAGE_LABELS,
  STATUS_LABELS,
  STATUS_TONES,
} from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { Feedback, isPending } from '../../data-access/feedbacks';
import { FeedbacksApi } from '../../data-access/feedbacks-api';
import { ToDoService } from '../../data-access/to-do-service';

@Component({
  selector: 'fa-case-page',
  standalone: false,
  templateUrl: './case-page.html',
  styleUrl: './case-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CasePage {
  private readonly api = inject(CasesApi);
  private readonly feedbacksApi = inject(FeedbacksApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  protected readonly auth = inject(AuthService);
  protected readonly labels = STATUS_LABELS;
  protected readonly stages = STAGE_LABELS;
  protected readonly tones = STATUS_TONES;
  protected readonly familyTones = FAMILY_TONES;
  protected readonly personName = personName;
  protected readonly problemText = problemText;

  protected readonly loading = new Task<CaseDetail>();
  protected readonly feedbacks = new Task<Feedback[]>();
  protected readonly acting = new Task();
  protected readonly isRecalling = signal(false);

  protected readonly isLocked = computed(() => isLocked(this.loading.value()?.status ?? 'draft'));
  /** Rien à envoyer si la fiche dit la même chose que l'avis en ligne. */
  protected readonly canSubmit = computed(() => {
    const { problems, is_unchanged } = this.loading.value()!;
    return problems.length === 0 && !is_unchanged && this.auth.can('submit_releases');
  });
  protected readonly editLabel = computed(() => {
    const { problems, is_unchanged } = this.loading.value()!;
    return is_unchanged
      ? "Corriger l'avis"
      : problems.length > 0
        ? 'Compléter la fiche'
        : 'Modifier la fiche';
  });
  protected readonly noticeTitle = computed(() => {
    const { online_version, is_unchanged } = this.loading.value()!;
    return this.isLocked()
      ? 'Avis envoyé'
      : online_version && !is_unchanged
        ? 'Prochaine version'
        : 'Avis';
  });
  /** Un avis envoyé se lit tel qu'il a été figé, pas tel que la fiche le composerait maintenant. */
  protected readonly notice = computed(() => {
    const item = this.loading.value()!;
    return this.isLocked() ? item.versions[0].content : item.preview;
  });
  protected readonly details = computed(() => {
    const { type, person } = this.loading.value()!;
    return type.fields
      .map((field) => ({
        field,
        label: FIELD_LABELS[field],
        value: fieldValue(person, field),
        isInternal: INTERNAL_FIELDS.has(field),
      }))
      .filter((row) => row.value);
  });

  protected readonly history = computed(() => historyOf(this.loading.value()!));
  protected readonly pendingCount = computed(
    () => this.feedbacks.value()?.filter(isPending).length ?? 0,
  );
  protected readonly isConclusive = computed(
    () => this.feedbacks.value()?.some((f) => f.status === 'conclusive') ?? false,
  );

  constructor() {
    void this.load();
    void this.loadFeedbacks();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.get(this.id));
  }

  protected loadFeedbacks(): Promise<boolean> {
    return this.feedbacks.run(() => this.feedbacksApi.list(this.id));
  }

  protected show(item: CaseDetail): void {
    void this.loading.run(() => Promise.resolve(item));
  }

  protected submit(): Promise<void> {
    return this.act(
      () => this.api.submit(this.id, this.loading.value()!.version),
      'Avis envoyé pour validation.',
    );
  }

  protected async recall(): Promise<void> {
    await this.act(() => this.api.recall(this.id), 'Avis repris. Vous pouvez le modifier.');
    this.isRecalling.set(false);
  }

  private async act(work: () => Promise<CaseDetail>, message: string): Promise<void> {
    const isDone = await this.acting.run(async () => {
      const item = await work();
      await this.loading.run(() => Promise.resolve(item));
    });
    if (isDone) {
      this.toast.show(message);
      void this.toDo.refresh();
    }
  }
}
