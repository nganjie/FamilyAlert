import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { releaseUrl } from '../../../shared/release-url';
import { ToastService } from '../../../shared/toast-service';
import { CaseDetail } from '../../data-access/cases';
import {
  CaseChannels,
  ChannelPublication,
  DELIVERY_LABELS,
  DELIVERY_TONES,
  placeOf,
  whatsappUrl,
} from '../../data-access/channels';
import { ChannelsApi } from '../../data-access/channels-api';
import { ToDoService } from '../../data-access/to-do-service';

/** Un e-mail part en quelques secondes : l'écran le suit un moment, puis s'arrête. */
const FOLLOW_DELAY = 4000;
const FOLLOW_LIMIT = 5;

/** Diffusion hors du site : affiche, WhatsApp, médias, et ce qu'il reste à retirer. */
@Component({
  selector: 'fa-case-channels',
  standalone: false,
  templateUrl: './case-channels.html',
  styleUrl: './case-channels.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseChannelsPanel {
  private readonly api = inject(ChannelsApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);

  readonly detail = input.required<CaseDetail>();

  protected readonly auth = inject(AuthService);
  protected readonly labels = DELIVERY_LABELS;
  protected readonly tones = DELIVERY_TONES;
  protected readonly placeOf = placeOf;
  protected readonly loading = new Task<CaseChannels>();
  protected readonly acting = new Task();
  protected readonly chosen = signal<ReadonlySet<string>>(new Set());

  protected readonly canPublish = computed(() => this.auth.can('publish_releases'));
  protected readonly online = computed(() => {
    const { online_version, stage, versions } = this.detail();
    return stage === 'active' ? versions.find((v) => v.number === online_version) : undefined;
  });
  protected readonly publications = computed(() => this.loading.value()?.publications ?? []);
  protected readonly toRemove = computed(() => this.publications().filter((p) => p.is_to_remove));
  protected readonly canWarnMedia = computed(() =>
    this.toRemove().some((p) => p.channel === 'media' && p.removal !== 'pending'),
  );
  /** Diffusions en cours de l'avis en ligne. */
  private readonly current = computed(() =>
    this.publications().filter(
      (p) =>
        p.version_number === this.online()?.number &&
        p.state !== 'cancelled' &&
        p.removal !== 'done',
    ),
  );
  protected readonly places = computed(() => {
    const find = (channel: 'poster' | 'whatsapp') =>
      this.current().find((p) => p.channel === channel);
    return { poster: find('poster'), whatsapp: find('whatsapp') };
  });
  protected readonly sent = computed(() => this.current().filter((p) => p.channel === 'media'));
  protected readonly media = computed(() => this.loading.value()?.media ?? []);
  protected readonly available = computed(() => this.media().filter((m) => !m.is_served));
  protected readonly removed = computed(() =>
    this.publications().filter((p) => p.state === 'done' && p.removal === 'done'),
  );
  protected readonly whatsapp = computed(() =>
    whatsappUrl(this.online()!.content, releaseUrl(this.detail().public_code!)),
  );

  private timer?: ReturnType<typeof setTimeout>;
  private followed = 0;

  constructor() {
    effect(() => {
      // Une publication ou un retrait change ce qui est à diffuser.
      this.detail();
      untracked(() => {
        this.followed = 0;
        void this.load();
      });
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  protected async load(): Promise<void> {
    await this.loading.run(() => this.api.get(this.detail().id));
    this.follow();
  }

  protected toggle(id: string): void {
    const next = new Set(this.chosen());
    if (!next.delete(id)) {
      next.add(id);
    }

    this.chosen.set(next);
  }

  protected download(): Promise<boolean> {
    return this.acting.run(async () => {
      const url = URL.createObjectURL(await this.api.poster(this.detail().id));
      const link = document.createElement('a');
      link.href = url;
      link.download = `avis-${this.detail().reference}.pdf`;
      link.click();
      // Le navigateur a besoin de l'adresse jusqu'au début du téléchargement.
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    });
  }

  protected confirm(channel: 'poster' | 'whatsapp'): Promise<void> {
    return this.act(
      () => this.api.confirm(this.detail().id, channel),
      channel === 'poster' ? 'Affichage noté.' : 'Partage noté.',
    );
  }

  protected async send(): Promise<void> {
    const ids = this.available()
      .filter((m) => this.chosen().has(m.id))
      .map((m) => m.id);
    await this.act(
      () => this.api.sendToMedia(this.detail().id, ids),
      ids.length > 1 ? "E-mails en cours d'envoi." : 'E-mail en cours d’envoi.',
    );
    this.chosen.set(new Set());
  }

  protected retry({ id }: ChannelPublication): Promise<void> {
    return this.act(() => this.api.retry(this.detail().id, id), 'Nouvel envoi en cours.');
  }

  protected remove({ id, state }: ChannelPublication): Promise<void> {
    return this.act(
      () => this.api.remove(this.detail().id, id),
      state === 'failed' ? 'Échec ignoré.' : 'Retrait noté.',
    );
  }

  protected warnMedia(): Promise<void> {
    return this.act(
      () => this.api.stopMedia(this.detail().id),
      "Consigne de retrait en cours d'envoi.",
    );
  }

  private async act(work: () => Promise<CaseChannels>, message: string): Promise<void> {
    const isDone = await this.acting.run(async () => {
      const value = await work();
      await this.loading.run(() => Promise.resolve(value));
    });
    if (isDone) {
      this.toast.show(message);
      this.followed = 0;
      this.follow();
    } else {
      // Un collègue a pu agir entre-temps : l'écran montre l'état réel.
      await this.load();
    }

    void this.toDo.refresh();
  }

  private follow(): void {
    clearTimeout(this.timer);
    const isPending = this.publications().some(
      (p) => p.state === 'pending' || p.removal === 'pending',
    );
    if (isPending && this.followed < FOLLOW_LIMIT) {
      this.followed++;
      this.timer = setTimeout(() => void this.load(), FOLLOW_DELAY);
    }
  }
}
