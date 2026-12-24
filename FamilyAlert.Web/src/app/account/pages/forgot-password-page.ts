import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ApiClient } from '../../core/api/api-client';
import { Task } from '../../core/api/task';
import { EMAIL, readyToSend } from '../../shared/forms';

@Component({
  selector: 'fa-forgot-password-page',
  standalone: false,
  template: `
    <main>
      <h1>Mot de passe oublié</h1>
      @if (isSent()) {
        <p role="status">
          Si cette adresse a un compte, un e-mail vient d'être envoyé avec un lien. Pensez à
          regarder dans les courriers indésirables.
        </p>
      } @else {
        <p>Vous recevrez un lien pour choisir un nouveau mot de passe.</p>
        <form [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
          <fa-field for="email" label="Adresse e-mail" [control]="form.controls.email">
            <input id="email" type="email" formControlName="email" autocomplete="username" />
          </fa-field>
          @if (sending.error(); as message) {
            <p class="notice" role="alert">{{ message }}</p>
          }
          <button type="submit" [disabled]="sending.running()">Recevoir un lien</button>
        </form>
      }
      <p><a routerLink="/connexion">Retour à la connexion</a></p>
    </main>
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
