import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { AuthService } from './auth-service';

export const WARNING_MS = 2 * 60_000;
export const RENEW_EVERY_MS = 5 * 60_000;
const TICK_MS = 10_000;
const ACTIVITY = ['pointerdown', 'keydown', 'wheel', 'touchmove'] as const;

/**
 * Prolonge la session tant que la personne agit, la ferme après une période sans activité, et prévient deux minutes
 * avant. Créé par les espaces connectés, détruit avec eux.
 */
@Injectable()
export class InactivityService {
  private readonly auth = inject(AuthService);
  private readonly now = signal(Date.now());
  private lastRenewal = Date.now();
  private wasActive = false;

  readonly isEnding = computed(() => {
    const session = this.auth.current();
    return session !== null && session.expiresAt - this.now() <= WARNING_MS;
  });

  /** Durée maximale atteinte : seule une nouvelle connexion permet de continuer. */
  readonly isFinal = computed(() => {
    const session = this.auth.current();
    return session !== null && session.expiresAt >= session.maxExpiresAt;
  });

  constructor() {
    const onActivity = () => (this.wasActive = true);
    // Un onglet mis en veille ne compte plus le temps : l'échéance est vérifiée à son réveil.
    const onVisible = () => this.check();
    const timer = setInterval(() => this.check(), TICK_MS);
    ACTIVITY.forEach((name) => document.addEventListener(name, onActivity, { passive: true }));
    document.addEventListener('visibilitychange', onVisible);
    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
      ACTIVITY.forEach((name) => document.removeEventListener(name, onActivity));
      document.removeEventListener('visibilitychange', onVisible);
    });
  }

  stay(): void {
    this.lastRenewal = Date.now();
    this.wasActive = false;
    void this.auth.renew().then(() => this.now.set(Date.now()));
  }

  private check(): void {
    const session = this.auth.current();
    this.now.set(Date.now());
    if (session === null) {
      return;
    }

    if (session.expiresAt <= Date.now()) {
      this.auth.expire();
    } else if (
      this.wasActive &&
      !this.isFinal() &&
      (this.isEnding() || Date.now() - this.lastRenewal >= RENEW_EVERY_MS)
    ) {
      this.stay();
    }
  }
}
