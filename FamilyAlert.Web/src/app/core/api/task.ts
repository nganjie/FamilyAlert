import { computed, signal } from '@angular/core';
import { messageOf } from './error-messages';

/** Suit un appel : en cours, résultat, message d'erreur. Le résultat d'un appel dépassé par un plus récent est ignoré. */
export class Task<T = void> {
  private readonly state = signal<{ running: boolean; value: T | null; error: string | null }>({
    running: false,
    value: null,
    error: null,
  });
  private latest = 0;

  readonly running = computed(() => this.state().running);
  readonly value = computed(() => this.state().value);
  readonly error = computed(() => this.state().error);

  /** Vrai si l'appel a réussi. La valeur précédente reste affichée pendant l'attente. */
  async run(work: () => Promise<T>): Promise<boolean> {
    const current = ++this.latest;
    this.state.update((s) => ({ ...s, running: true, error: null }));
    try {
      const value = await work();
      if (current === this.latest) {
        this.state.set({ running: false, value, error: null });
      }

      return current === this.latest;
    } catch (error) {
      if (current === this.latest) {
        this.state.update((s) => ({ ...s, running: false, error: messageOf(error) }));
      }

      return false;
    }
  }

  reset(): void {
    this.latest++;
    this.state.set({ running: false, value: null, error: null });
  }
}
