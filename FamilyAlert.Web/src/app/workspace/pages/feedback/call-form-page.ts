import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Task } from '../../../core/api/task';
import { optionsOf } from '../../../shared/establishment-labels';
import { phoneValidator, readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import { CaseListItem, personName } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import {
  CHANNEL_LABELS,
  FeedbackChannel,
  FOLLOW_UP_LABELS,
  FollowUp,
} from '../../data-access/feedbacks';
import { FeedbacksApi } from '../../data-access/feedbacks-api';
import { ToDoService } from '../../data-access/to-do-service';

const CASE_COUNT = 5;

/** Noter un appel en moins de trente secondes, le téléphone à la main. */
@Component({
  selector: 'fa-call-form-page',
  standalone: false,
  templateUrl: './call-form-page.html',
  styleUrl: './call-form-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CallFormPage {
  private readonly cases = inject(CasesApi);
  private readonly feedbacks = inject(FeedbacksApi);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);
  /** Le même à chaque essai : une réponse perdue ne note pas l'appel deux fois. */
  private readonly newId = crypto.randomUUID();

  protected readonly location = inject(Location);
  protected readonly personName = personName;
  protected readonly channels = optionsOf(CHANNEL_LABELS).filter(
    (c) => c.value !== 'public_form' && c.value !== 'match',
  );
  protected readonly followUps = optionsOf(FOLLOW_UP_LABELS);
  protected readonly searching = new Task<CaseListItem[]>();
  protected readonly saving = new Task();
  protected readonly chosen = signal<{ id: string; name: string; reference: string } | null>(null);
  protected readonly isCaseMissing = signal(false);
  protected readonly q = new FormControl('', { nonNullable: true });
  protected readonly form = inject(NonNullableFormBuilder).group({
    channel: 'call',
    summary: ['', [Validators.required, Validators.maxLength(500)]],
    follow_up: 'call_back',
    caller_name: ['', Validators.maxLength(120)],
    caller_phone: ['', phoneValidator],
  });

  constructor() {
    const id = inject(ActivatedRoute).snapshot.queryParamMap.get('dossier');
    void (id ? this.find(id) : this.search());
  }

  protected search(): Promise<boolean> {
    return this.searching.run(
      async () => (await this.cases.search({ q: this.q.value, limit: CASE_COUNT })).data,
    );
  }

  protected choose(item: CaseListItem): void {
    this.chosen.set({ id: item.id, name: personName(item), reference: item.reference });
    this.isCaseMissing.set(false);
  }

  protected change(): void {
    this.chosen.set(null);
    void this.search();
  }

  protected async submit(event: Event): Promise<void> {
    const chosen = this.chosen();
    this.isCaseMissing.set(!chosen);
    if (!readyToSend(this.form, event) || !chosen) {
      return;
    }

    const { channel, summary, follow_up, caller_name, caller_phone } = this.form.getRawValue();
    const isDone = await this.saving.run(async () => {
      await this.feedbacks.record(chosen.id, {
        id: this.newId,
        channel: channel as FeedbackChannel,
        summary,
        follow_up: follow_up as FollowUp,
        caller_name: caller_name.trim() || null,
        caller_phone: caller_phone.trim() || null,
      });
    });
    if (isDone) {
      this.toast.show('Information enregistrée.');
      void this.toDo.refresh();
      await this.router.navigate(['/espace/dossiers', chosen.id]);
    }
  }

  private async find(id: string): Promise<void> {
    const isFound = await this.searching.run(async () => {
      const { reference, person } = await this.cases.get(id);
      this.chosen.set({ id, name: personName(person), reference });
      return [];
    });
    if (!isFound) {
      void this.search();
    }
  }
}
