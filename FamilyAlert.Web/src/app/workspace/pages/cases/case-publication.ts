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
import { releaseUrl } from '../../../shared/release-url';
import { ToastService } from '../../../shared/toast-service';
import { CaseDetail, WITHDRAWAL_REASONS, WithdrawalReason } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { ChannelsApi } from '../../data-access/channels-api';
import { MediaChoice } from '../../data-access/channels';
import { ToDoService } from '../../data-access/to-do-service';

/** Refus qui signifient que l'état affiché est dépassé. */
const OUTDATED = [
  'case.already_published',
  'case.not_approved',
  'case.not_online',
  'case.not_active',
  'data.concurrent_update',
];

/** Mise en ligne d'un avis approuvé, lien de l'avis en ligne et retrait. */
@Component({
  selector: 'fa-case-publication',
  standalone: false,
  templateUrl: './case-publication.html',
  styleUrl: './case-publication.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CasePublication {
  private readonly api = inject(CasesApi);
  private readonly channels = inject(ChannelsApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);

  readonly detail = input.required<CaseDetail>();
  readonly changed = output<CaseDetail>();

  protected readonly auth = inject(AuthService);
  protected readonly reasons = Object.entries(WITHDRAWAL_REASONS).filter(
    ([reason]) => reason !== 'replaced' && reason !== 'case_closed',
  );
  protected readonly acting = new Task();
  protected readonly dialog = signal<'publish' | 'withdraw' | null>(null);
  protected readonly media = new Task<MediaChoice[]>();
  protected readonly sendsToMedia = signal(true);
  protected readonly mediaNames = computed(() =>
    (this.media.value() ?? []).map((m) => m.name).join(', '),
  );
  protected readonly missing = signal<'reason' | 'comment' | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: '' as WithdrawalReason | '',
    comment: '',
  });

  protected readonly latest = computed(() => this.detail().versions.at(0));
  protected readonly online = computed(() => {
    const { online_version, versions } = this.detail();
    return versions.find((v) => v.number === online_version);
  });
  protected readonly withdrawn = computed(() =>
    this.detail().status === 'withdrawn' ? this.latest()?.publication : null,
  );
  protected readonly url = computed(() => releaseUrl(this.detail().public_code!));

  protected open(dialog: 'publish' | 'withdraw'): void {
    this.acting.reset();
    this.missing.set(null);
    this.form.reset();
    this.dialog.set(dialog);
    if (dialog === 'publish') {
      this.sendsToMedia.set(true);
      this.media.reset();
      void this.media.run(async () => (await this.channels.get(this.detail().id)).media);
    }
  }

  protected async copy(): Promise<void> {
    await navigator.clipboard.writeText(this.url());
    this.toast.show('Lien copié.');
  }

  protected publish(): Promise<void> {
    const { id, versions } = this.detail();
    const sendsToMedia = this.sendsToMedia() && this.mediaNames() !== '';
    return this.act(
      () => this.api.publish(id, versions[0].number, sendsToMedia),
      sendsToMedia ? "Avis en ligne. E-mails aux médias en cours d'envoi." : 'Avis en ligne.',
    );
  }

  protected async withdraw(): Promise<void> {
    const { reason, comment } = this.form.getRawValue();
    const text = comment.trim();
    this.missing.set(!reason ? 'reason' : reason === 'other' && !text ? 'comment' : null);
    if (!reason || this.missing()) {
      return;
    }

    const { id, online_version } = this.detail();
    await this.act(
      () => this.api.withdraw(id, online_version!, reason, text || null),
      "L'avis n'est plus en ligne.",
    );
  }

  private async act(work: () => Promise<CaseDetail>, message: string): Promise<void> {
    const isDone = await this.acting.run(async () => {
      try {
        this.changed.emit(await work());
      } catch (error) {
        if (OUTDATED.includes(ApiError.from(error).code)) {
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
