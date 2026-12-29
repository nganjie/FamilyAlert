import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Task } from '../../../core/api/task';
import { optionsOf } from '../../../shared/establishment-labels';
import { readyToSend } from '../../../shared/forms';
import { describe, SEARCH_STATUS_LABELS, SEARCH_STATUS_TONES } from '../../../shared/searches';
import { ToastService } from '../../../shared/toast-service';
import {
  DISABLE_REASONS,
  DisableReason,
  SearchDetail,
  SearchModerationApi,
} from '../../data-access/searches-api';

/** Une demande, sans le demandeur ni les dossiers proposés. */
@Component({
  selector: 'fa-search-detail-page',
  standalone: false,
  templateUrl: './search-detail-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchDetailPage {
  private readonly api = inject(SearchModerationApi);
  private readonly toast = inject(ToastService);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  protected readonly labels = SEARCH_STATUS_LABELS;
  protected readonly tones = SEARCH_STATUS_TONES;
  protected readonly reasons = DISABLE_REASONS;
  protected readonly reasonOptions = optionsOf(DISABLE_REASONS);
  protected readonly loading = new Task<SearchDetail>();
  protected readonly acting = new Task();
  protected readonly isDisabling = signal(false);
  protected readonly isCommentMissing = signal(false);
  protected readonly rows = computed(() => describe(this.loading.value()!.person));
  protected readonly hasReports = computed(() =>
    this.loading.value()!.reports.some((r) => !r.is_handled),
  );
  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: ['', Validators.required],
    comment: ['', Validators.maxLength(500)],
  });

  constructor() {
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.get(this.id));
  }

  protected open(isOpen: boolean): void {
    this.acting.reset();
    this.form.reset();
    this.isCommentMissing.set(false);
    this.isDisabling.set(isOpen);
  }

  protected async disable(): Promise<void> {
    const { reason, comment } = this.form.getRawValue();
    this.isCommentMissing.set(reason === 'other' && !comment.trim());
    if (readyToSend(this.form) && !this.isCommentMissing()) {
      await this.act(
        () => this.api.disable(this.id, reason as DisableReason, comment.trim() || null),
        'Demande arrêtée.',
      );
    }
  }

  protected clearReports(): Promise<void> {
    return this.act(() => this.api.clearReports(this.id), 'Signalements classés.');
  }

  private async act(work: () => Promise<unknown>, done: string): Promise<void> {
    const isDone = await this.acting.run(async () => {
      await work();
    });
    if (isDone) {
      this.isDisabling.set(false);
      this.toast.show(done);
      await this.load();
    }
  }
}
