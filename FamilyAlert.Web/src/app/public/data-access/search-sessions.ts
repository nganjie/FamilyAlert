import { Injectable } from '@angular/core';

/** Sessions de suivi, gardées jusqu'à la fermeture de l'onglet : recharger la page ne coûte pas un SMS. */
@Injectable({ providedIn: 'root' })
export class SearchSessions {
  private readonly known = new Map<string, string>();

  get(trackingCode: string): string | null {
    try {
      return sessionStorage.getItem(key(trackingCode));
    } catch {
      // Stockage bloqué par le navigateur.
      return this.known.get(trackingCode) ?? null;
    }
  }

  set(trackingCode: string, session: string): void {
    this.known.set(trackingCode, session);
    try {
      sessionStorage.setItem(key(trackingCode), session);
    } catch {
      // La session reste en mémoire.
    }
  }

  clear(trackingCode: string): void {
    this.known.delete(trackingCode);
    try {
      sessionStorage.removeItem(key(trackingCode));
    } catch {
      // Rien à effacer.
    }
  }
}

const key = (trackingCode: string) => `fa.search.${trackingCode}`;
