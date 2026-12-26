import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { ToastService } from '../../../shared/toast-service';
import {
  CaseDetail,
  CORRECTION_REASONS,
  CorrectionReason,
  ReleaseVersion,
} from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { ToDoService } from '../../data-access/to-do-service';

/** Lire un avis et décider, en moins d'une minute et d'abord sur un téléphone. */
@Component({
  selector: 'fa-review-page',
  standalone: false,
  templateUrl: './review-page.html',
  styleUrl: './review-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewPage {
  private readonly api = inject(CasesApi);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);

  protected readonly auth = inject(AuthService);
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  protected readonly reasons = Object.entries(CORRECTION_REASONS) as [CorrectionReason, string][];
  protected readonly loading = new Task<CaseDetail>();
  protected readonly acting = new Task();
  protected readonly isReturning = signal(false);
  /** Le motif ou le commentaire manque. */
  protected readonly missing = signal<'reason' | 'comment' | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: ['' as CorrectionReason | ''],
    comment: [''],
  });

  protected readonly release = computed<ReleaseVersion | undefined>(
    () => this.loading.value()?.versions[0],
  );

  constructor() {
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.get(this.id));
  }

  protected approve(): Promise<void> {
    return this.decide((number) => this.api.approve(this.id, number), 'Avis approuvé.');
  }

  protected askCorrection(): void {
    this.form.reset();
    this.missing.set(null);
    this.acting.reset();
    this.isReturning.set(true);
  }

  protected async returnForCorrection(): Promise<void> {
    const { reason, comment } = this.form.getRawValue();
    const text = comment.trim();
    this.missing.set(!reason ? 'reason' : reason === 'other' && !text ? 'comment' : null);
    if (!reason || this.missing()) {
      return;
    }

    await this.decide(
      (number) => this.api.returnForCorrection(this.id, number, reason, text || null),
      'Correction demandée.',
    );
  }

  private async decide(
    work: (number: number) => Promise<CaseDetail>,
    message: string,
  ): Promise<void> {
    let isTaken = false;
    const isDone = await this.acting.run(async () => {
      try {
        await work(this.release()!.number);
      } catch (error) {
        isTaken = ApiError.from(error).code === 'case.already_decided';
        if (!isTaken) {
          throw error;
        }
      }
    });
    if (!isDone) {
      return;
    }

    void this.toDo.refresh();
    this.isReturning.set(false);
    if (isTaken) {
      // La page montre alors ce qui a été décidé, et par qui.
      await this.load();
      return;
    }

    this.toast.show(message);
    await this.router.navigate(['/espace/dossiers', this.id], { replaceUrl: true });
  }
}
