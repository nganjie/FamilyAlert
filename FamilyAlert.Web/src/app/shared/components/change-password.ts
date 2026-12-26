import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ApiClient } from '../../core/api/api-client';
import { Task } from '../../core/api/task';
import { ToastService } from '../toast-service';
import { NEW_PASSWORD, readyToSend } from '../forms';

@Component({
  selector: 'fa-change-password',
  standalone: false,
  template: `
    <form class="stack" [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
      <fa-password-input
        inputId="current-password"
        label="Mot de passe actuel"
        autocomplete="current-password"
        [control]="form.controls.current"
      />
      <fa-password-input
        inputId="new-password"
        label="Nouveau mot de passe"
        hint="Au moins 10 caractères. Une phrase est plus sûre et plus facile à retenir."
        [control]="form.controls.next"
      />
      @if (sending.error(); as message) {
        <fa-error [text]="message" />
      }
      <div class="actions">
        <button
          type="submit"
          class="btn"
          [disabled]="sending.running()"
          [attr.aria-busy]="sending.running()"
        >
          Changer le mot de passe
        </button>
      </div>
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangePassword {
  private readonly api = inject(ApiClient);
  private readonly toast = inject(ToastService);

  protected readonly form = inject(NonNullableFormBuilder).group({
    current: ['', Validators.required],
    next: ['', NEW_PASSWORD],
  });
  protected readonly sending = new Task();

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const { current, next } = this.form.getRawValue();
    const body = { current_password: current, new_password: next };
    if (await this.sending.run(() => this.api.put('/me/password', body))) {
      this.form.reset();
      this.toast.show('Mot de passe changé. Vos autres appareils ont été déconnectés.');
    }
  }
}
