import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ApiClient } from '../../../core/api/api-client';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { NAME, PHONE, readyToSend } from '../../../shared/forms';

@Component({
  selector: 'fa-account-page',
  standalone: false,
  template: `
    <main>
      <h1>Mon compte</h1>
      <p>Adresse de connexion : {{ auth.me()?.email }}</p>
      <form [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
        <h2>Mes coordonnées</h2>
        <fa-field for="name" label="Nom et prénom" [control]="form.controls.name">
          <input id="name" formControlName="name" autocomplete="name" />
        </fa-field>
        <fa-field for="phone" label="Téléphone" [control]="form.controls.phone">
          <input id="phone" type="tel" formControlName="phone" autocomplete="tel" />
        </fa-field>
        @if (saving.error(); as message) {
          <p class="notice" role="alert">{{ message }}</p>
        }
        @if (isSaved()) {
          <p role="status">Coordonnées enregistrées.</p>
        }
        <button type="submit" [disabled]="saving.running()">Enregistrer</button>
      </form>
      <h2>Mot de passe</h2>
      <fa-change-password />
    </main>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPage {
  private readonly api = inject(ApiClient);
  protected readonly auth = inject(AuthService);

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: [this.auth.me()?.name ?? '', NAME],
    phone: [this.auth.me()?.phone ?? '', PHONE],
  });
  protected readonly saving = new Task();
  protected readonly isSaved = signal(false);

  protected async submit(event: Event): Promise<void> {
    this.isSaved.set(false);
    if (!readyToSend(this.form, event)) {
      return;
    }

    this.isSaved.set(
      await this.saving.run(async () => {
        await this.api.put('/me', this.form.getRawValue());
        await this.auth.reloadMe();
      }),
    );
  }
}
