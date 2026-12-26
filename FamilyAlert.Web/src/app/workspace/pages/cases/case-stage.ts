import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ApiError } from '../../../core/api/api-error';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { ToastService } from '../../../shared/toast-service';
import { ClosureReason, REASON_LABELS } from '../../data-access/case-types';
import { CaseDetail } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { ToDoService } from '../../data-access/to-do-service';

type Dialog = 'close' | 'reopen' | 'suspend' | 'resume';

/** Suspension et clôture d'un dossier, et leur retour en arrière. */
@Component({
  selector: 'fa-case-stage',
  standalone: false,
  templateUrl: './case-stage.html',
  styleUrl: './case-publication.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseStagePanel {
  private readonly api = inject(CasesApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);

  readonly detail = input.required<CaseDetail>();
  /** Informations encore à traiter. */
  readonly pending = input(0);
  /** Une information concluante propose la clôture, sans jamais la décider. */
  readonly isConclusive = input(false);
  readonly changed = output<CaseDetail>();

  protected readonly auth = inject(AuthService);
  protected readonly labels = REASON_LABELS;
  protected readonly acting = new Task();
  protected readonly dialog = signal<Dialog | null>(null);
  protected readonly missing = signal<'reason' | 'comment' | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: '' as ClosureReason | '',
    comment: '',
  });

  protected readonly reasons = computed(() => [
    ...new Set<ClosureReason>([...this.detail().closure_reasons, 'other']),
  ]);
  protected readonly last = computed(() => this.detail().events.at(0));
  protected readonly isOnline = computed(() => this.detail().online_version !== null);

  protected open(dialog: Dialog): void {
    this.acting.reset();
    this.missing.set(null);
    this.form.reset();
    this.dialog.set(dialog);
  }

  protected async close(): Promise<void> {
    const { reason, comment } = this.form.getRawValue();
    const text = comment.trim();
    this.missing.set(!reason ? 'reason' : reason === 'other' && !text ? 'comment' : null);
    if (reason && !this.missing()) {
      await this.act(
        () => this.api.close(this.detail().id, reason, text || null),
        'Dossier clôturé.',
      );
    }
  }

  protected async suspend(): Promise<void> {
    const comment = this.form.getRawValue().comment.trim();
    this.missing.set(comment ? null : 'comment');
    if (comment) {
      await this.act(() => this.api.suspend(this.detail().id, comment), 'Dossier suspendu.');
    }
  }

  protected resume(): Promise<void> {
    return this.act(() => this.api.resume(this.detail().id), 'Dossier repris.');
  }

  protected reopen(): Promise<void> {
    return this.act(() => this.api.reopen(this.detail().id), 'Dossier rouvert.');
  }

  private async act(work: () => Promise<CaseDetail>, message: string): Promise<void> {
    const isDone = await this.acting.run(async () => {
      try {
        this.changed.emit(await work());
      } catch (error) {
        // Quelqu'un d'autre vient d'agir : montrer l'état réel avec le message.
        if (['case.stage_changed', 'data.concurrent_update'].includes(ApiError.from(error).code)) {
          this.changed.emit(await this.api.get(this.detail().id));
          this.dialog.set(null);
        }

        throw error;
      }
    });
    void this.toDo.refresh();
    if (isDone) {
      this.dialog.set(null);
      this.toast.show(message);
    }
  }
}
