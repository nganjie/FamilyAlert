import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { readablePhone } from '../../../shared/components/notice';
import { optionsOf } from '../../../shared/establishment-labels';
import { ToastService } from '../../../shared/toast-service';
import { personName } from '../../data-access/cases';
import {
  CallerContact,
  CHANNEL_ICONS,
  CHANNEL_LABELS,
  Feedback,
  FEEDBACK_STATUS_LABELS,
  FEEDBACK_STATUS_TONES,
  FeedbackStatus,
  FOLLOW_UP_LABELS,
  isPending,
  RELATIONSHIP_LABELS,
} from '../../data-access/feedbacks';
import { FeedbacksApi } from '../../data-access/feedbacks-api';
import { ToDoService } from '../../data-access/to-do-service';

/** Informations reçues : lecture, coordonnées à la demande et traitement. */
@Component({
  selector: 'fa-feedback-list',
  standalone: false,
  templateUrl: './feedback-list.html',
  styleUrl: './feedback-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FeedbackList {
  private readonly api = inject(FeedbacksApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);

  readonly feedbacks = input.required<Feedback[]>();
  /** Dans un dossier, la personne est déjà connue. */
  readonly hidesCase = input(false, { transform: booleanAttribute });
  readonly changed = output();

  protected readonly auth = inject(AuthService);
  protected readonly personName = personName;
  protected readonly isPending = isPending;
  protected readonly readablePhone = readablePhone;
  protected readonly channels = CHANNEL_LABELS;
  protected readonly icons = CHANNEL_ICONS;
  protected readonly relationships = RELATIONSHIP_LABELS;
  protected readonly labels = FEEDBACK_STATUS_LABELS;
  protected readonly tones = FEEDBACK_STATUS_TONES;
  protected readonly followUps = FOLLOW_UP_LABELS;
  protected readonly followUpOptions = optionsOf(FOLLOW_UP_LABELS);
  protected readonly statuses: { value: FeedbackStatus; label: string; detail: string }[] = [
    { value: 'to_verify', label: 'À vérifier', detail: 'La vérification est en cours.' },
    { value: 'conclusive', label: 'Concluant', detail: 'Le service habilité a confirmé.' },
    { value: 'inconclusive', label: 'Non concluant', detail: "L'information ne mène à rien." },
  ];

  protected readonly acting = new Task();
  protected readonly revealing = new Task();
  protected readonly contacts = signal<Record<string, CallerContact>>({});
  protected readonly handled = signal<Feedback | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    status: 'to_verify' as FeedbackStatus,
    follow_up: 'call_back',
    note: '',
  });

  protected open(feedback: Feedback): void {
    this.acting.reset();
    this.form.setValue({
      status: feedback.status === 'new' ? 'to_verify' : feedback.status,
      follow_up: feedback.follow_up ?? 'call_back',
      note: feedback.note ?? '',
    });
    this.handled.set(feedback);
  }

  protected async reveal(id: string): Promise<void> {
    await this.revealing.run(async () => {
      const contact = await this.api.contact(id);
      this.contacts.update((known) => ({ ...known, [id]: contact }));
    });
  }

  protected async save(): Promise<void> {
    const { id, version } = this.handled()!;
    const { status, follow_up, note } = this.form.getRawValue();
    const isDone = await this.acting.run(async () => {
      await this.api.handle(id, {
        status,
        follow_up: follow_up as Feedback['follow_up'] & string,
        note: note.trim() || null,
        version,
      });
    });
    if (isDone) {
      this.handled.set(null);
      this.toast.show('Information mise à jour.');
      this.changed.emit();
      void this.toDo.refresh();
    }
  }
}
