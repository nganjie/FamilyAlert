import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Task } from '../../../core/api/task';
import { readablePhone } from '../../../shared/components/notice';
import { readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import { personName } from '../../data-access/cases';
import { CallerContact, RELATIONSHIP_LABELS } from '../../data-access/feedbacks';
import {
  compare,
  MATCH_STATUS_LABELS,
  MATCH_STATUS_TONES,
  MatchDetail,
  RESULT_LABELS,
  RESULT_TONES,
} from '../../data-access/matches';
import { MatchesApi } from '../../data-access/matches-api';
import { ToDoService } from '../../data-access/to-do-service';

type Action = 'accept' | 'confirm' | 'dismiss' | 'report';

/** Examen d'une piste : la demande et le dossier côte à côte, puis la décision. */
@Component({
  selector: 'fa-match-page',
  standalone: false,
  templateUrl: './match-page.html',
  styleUrl: './match-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MatchPage {
  private readonly api = inject(MatchesApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);
  private readonly forms = inject(NonNullableFormBuilder);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  protected readonly personName = personName;
  protected readonly readablePhone = readablePhone;
  protected readonly relationships = RELATIONSHIP_LABELS;
  protected readonly labels = MATCH_STATUS_LABELS;
  protected readonly tones = MATCH_STATUS_TONES;
  protected readonly results = RESULT_LABELS;
  protected readonly resultTones = RESULT_TONES;

  protected readonly loading = new Task<MatchDetail>();
  protected readonly acting = new Task();
  protected readonly revealing = new Task<CallerContact>();
  protected readonly action = signal<Action | null>(null);
  protected readonly isReported = signal(false);
  protected readonly rows = computed(() => {
    const match = this.loading.value();
    return match?.person ? compare(match, match.person) : [];
  });
  protected readonly dismissForm = this.forms.group({ comment: ['', Validators.maxLength(500)] });
  protected readonly reportForm = this.forms.group({
    comment: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(500)]],
  });

  constructor() {
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.get(this.id));
  }

  protected open(action: Action | null): void {
    this.acting.reset();
    this.dismissForm.reset();
    this.reportForm.reset();
    this.action.set(action);
  }

  protected accept(): Promise<void> {
    return this.decide(
      () => this.api.accept(this.id),
      'Piste jugée plausible. Elle est notée dans le dossier.',
    );
  }

  protected confirm(): Promise<void> {
    return this.decide(() => this.api.confirm(this.id), 'Piste confirmée.');
  }

  protected async dismiss(): Promise<void> {
    if (readyToSend(this.dismissForm)) {
      const comment = this.dismissForm.getRawValue().comment.trim() || null;
      await this.decide(() => this.api.dismiss(this.id, comment), 'Piste écartée.');
    }
  }

  protected async report(): Promise<void> {
    if (
      readyToSend(this.reportForm) &&
      (await this.acting.run(() => this.api.report(this.id, this.reportForm.getRawValue().comment)))
    ) {
      this.action.set(null);
      this.isReported.set(true);
      this.toast.show('Demande signalée à la plateforme.');
    }
  }

  protected reveal(): Promise<boolean> {
    return this.revealing.run(() => this.api.contact(this.id));
  }

  private async decide(work: () => Promise<unknown>, done: string): Promise<void> {
    const isDone = await this.acting.run(async () => {
      await work();
    });
    if (isDone) {
      this.action.set(null);
      this.toast.show(done);
    }

    // Même en cas de refus : un collègue a peut-être déjà décidé.
    await this.load();
    void this.toDo.refresh();
  }
}
