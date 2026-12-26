import { computed, signal } from '@angular/core';
import { ApiError } from '../core/api/api-error';
import { messageOf } from '../core/api/error-messages';

const DELAY_MS = 900;
const RETRY_MS = 5000;

export type AutosaveStatus =
  | 'idle'
  /** Une saisie n'est pas encore partie. */
  | 'waiting'
  | 'saving'
  | 'saved'
  /** Le service ne répond pas : un nouvel essai suit. */
  | 'offline'
  /** La saisie n'est pas valable : rien ne part avant sa correction. */
  | 'invalid'
  /** Refus de l'API ; `error` dit lequel. */
  | 'refused';

/**
 * Enregistre après une courte pause dans la saisie, un seul appel à la fois.
 * Une panne est suivie d'un nouvel essai ; un conflit (409) arrête tout.
 */
export class Autosave {
  private readonly current = signal<AutosaveStatus>('idle');
  private readonly refusal = signal<string | null>(null);
  private readonly blocked = signal(false);
  private timer: ReturnType<typeof setTimeout> | undefined;
  private running: Promise<void> | null = null;
  private revision = 0;
  private savedRevision = 0;

  readonly status = this.current.asReadonly();
  readonly error = this.refusal.asReadonly();
  /** Quelqu'un d'autre a changé la même donnée : il faut recharger. */
  readonly isBlocked = this.blocked.asReadonly();
  readonly hasUnsaved = computed(() => !['idle', 'saved'].includes(this.current()));

  constructor(private readonly save: () => Promise<void>) {}

  /** À appeler à chaque saisie. */
  touch(isValid = true): void {
    this.revision++;
    if (this.blocked()) {
      return;
    }

    clearTimeout(this.timer);
    this.current.set(isValid ? 'waiting' : 'invalid');
    if (isValid) {
      this.schedule(DELAY_MS);
    }
  }

  /** Enregistre sans attendre. Vrai si plus rien n'est à enregistrer. */
  async flush(): Promise<boolean> {
    clearTimeout(this.timer);
    this.running ??= this.run().finally(() => (this.running = null));
    await this.running;
    return this.revision === this.savedRevision;
  }

  stop(): void {
    clearTimeout(this.timer);
    this.blocked.set(true);
  }

  private schedule(delay: number): void {
    this.timer = setTimeout(() => void this.flush(), delay);
  }

  private async run(): Promise<void> {
    while (
      this.revision !== this.savedRevision &&
      !this.blocked() &&
      this.current() !== 'invalid'
    ) {
      const revision = this.revision;
      this.current.set('saving');
      try {
        await this.save();
        this.savedRevision = revision;
        this.refusal.set(null);
        if (revision === this.revision) {
          this.current.set('saved');
        }
      } catch (error) {
        this.fail(ApiError.from(error));
        return;
      }
    }
  }

  private fail(error: ApiError): void {
    if (this.current() === 'invalid' || this.blocked()) {
      return;
    }

    clearTimeout(this.timer);
    if (error.status === 0 || error.status >= 500) {
      this.current.set('offline');
      this.schedule(RETRY_MS);
      return;
    }

    this.current.set('refused');
    this.refusal.set(messageOf(error));
    this.blocked.set(error.status === 409);
  }
}
