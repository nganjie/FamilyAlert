import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';

@Component({
  selector: 'fa-super-admin-account-page',
  standalone: false,
  template: `
    <main>
      <h1>Mon compte</h1>
      <p>Adresse de connexion : {{ auth.me()?.email }}</p>
      <h2>Mot de passe</h2>
      <fa-change-password />
    </main>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SuperAdminAccountPage {
  protected readonly auth = inject(AuthService);
}
