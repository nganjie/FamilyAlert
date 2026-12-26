import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ApiClient } from '../../../core/api/api-client';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { ToastService } from '../../../shared/toast-service';
import { NAME, PHONE, readyToSend } from '../../../shared/forms';

@Component({
  selector: 'fa-account-page',
  standalone: false,
  template: `
    <div class="page narrow">
      <div class="page-header">
        <div>
          <h1>Mon compte</h1>
          <p>{{ auth.me()?.email }}</p>
        </div>
      </div>
      <form class="card" [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
        <h2>Mes coordonnées</h2>
        <div class="fields is-double">
          <fa-field for="name" label="Nom et prénom" [control]="form.controls.name">
            <input id="name" formControlName="name" autocomplete="name" />
          </fa-field>
          <fa-field for="phone" label="Téléphone" [control]="form.controls.phone">
            <input id="phone" type="tel" formControlName="phone" autocomplete="tel" />
          </fa-field>
        </div>
        @if (saving.error(); as message) {
          <fa-error [text]="message" />
        }
        <div class="actions">
          <button
            type="submit"
            class="btn"
            [disabled]="saving.running()"
            [attr.aria-busy]="saving.running()"
          >
            Enregistrer
          </button>
        </div>
      </form>
      <section class="card">
        <h2>Mot de passe</h2>
        <fa-change-password />
      </section>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPage {
  private readonly api = inject(ApiClient);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: [this.auth.me()?.name ?? '', NAME],
    phone: [this.auth.me()?.phone ?? '', PHONE],
  });
  protected readonly saving = new Task();

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const isSaved = await this.saving.run(async () => {
      await this.api.put('/me', this.form.getRawValue());
      await this.auth.reloadMe();
    });
    if (isSaved) {
      this.toast.show('Coordonnées enregistrées.');
    }
  }
}
