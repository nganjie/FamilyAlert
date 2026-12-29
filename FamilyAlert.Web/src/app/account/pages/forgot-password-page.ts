import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ApiClient } from '../../core/api/api-client';
import { Task } from '../../core/api/task';
import { EMAIL, readyToSend } from '../../shared/forms';

@Component({
  selector: 'fa-forgot-password-page',
  standalone: false,
  template: `
    <div class="page">
      <h1>Mot de passe oublié</h1>
      @if (isSent()) {
        <div class="message" data-tone="teal" role="status">
          <svg faIcon="mail"></svg>
          <p>
            Si cette adresse a un compte, un e-mail vient d'être envoyé avec un lien. Pensez à
            regarder dans les courriers indésirables.
          </p>
        </div>
      } @else {
        <p class="muted">Vous recevrez un lien pour choisir un nouveau mot de passe.</p>
        <form class="stack" [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
          <fa-field for="email" label="Adresse e-mail" [control]="form.controls.email">
            <div class="adorned">
              <svg faIcon="mail"></svg
              ><input id="email" type="email" formControlName="email" autocomplete="username" />
            </div>
          </fa-field>
          @if (sending.error(); as message) {
            <fa-error [text]="message" />
          }
          <button
            type="submit"
            class="btn btn-block"
            [disabled]="sending.running()"
            [attr.aria-busy]="sending.running()"
          >
            Recevoir un lien
          </button>
        </form>
      }
      <p>
        <a class="with-icon" routerLink="/connexion"
          ><svg faIcon="arrow-left"></svg>Retour à la connexion</a
        >
      </p>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordPage {
  private readonly api = inject(ApiClient);

  protected readonly form = inject(NonNullableFormBuilder).group({ email: ['', EMAIL] });
  protected readonly sending = new Task();
  protected readonly isSent = signal(false);

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const email = this.form.getRawValue().email.trim();
    this.isSent.set(
      await this.sending.run(() => this.api.post('/auth/forgot-password', { email })),
    );
  }
}
