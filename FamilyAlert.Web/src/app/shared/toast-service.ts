import { Injectable, signal } from '@angular/core';

export const TOAST_MS = 5_000;

/** Annonce brève d'une réussite. Jamais pour une erreur : elle disparaîtrait avant d'être corrigée. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly current = signal<string | null>(null);
  private timer?: ReturnType<typeof setTimeout>;

  readonly text = this.current.asReadonly();

  show(text: string): void {
    clearTimeout(this.timer);
    this.current.set(text);
    this.timer = setTimeout(() => this.current.set(null), TOAST_MS);
  }
}
