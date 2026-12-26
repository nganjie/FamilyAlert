import { inject, Injectable } from '@angular/core';
import { readSession } from '../../core/auth/session-store';
import { CountKind, ReleasesApi } from './releases-api';

const SEEN_KEY = 'fa_seen';

/**
 * Compte les consultations et les partages d'un avis. Rien ne décrit le visiteur, et la liste des avis
 * déjà comptés reste dans son onglet.
 */
@Injectable({ providedIn: 'root' })
export class AudienceCounter {
  private readonly api = inject(ReleasesApi);

  /** Une fois par onglet : recharger la page ne compte pas deux fois. */
  view(code: string): void {
    const seen = (sessionStorage.getItem(SEEN_KEY) ?? '').split(' ').filter(Boolean);
    if (!seen.includes(code)) {
      sessionStorage.setItem(SEEN_KEY, [...seen, code].join(' '));
      this.add(code, 'view');
    }
  }

  add(code: string, kind: CountKind): void {
    // Le personnel qui relit un avis n'est pas son public.
    if (readSession() === null) {
      // Un comptage raté ne regarde pas le visiteur.
      this.api.count(code, kind).catch(() => undefined);
    }
  }
}
