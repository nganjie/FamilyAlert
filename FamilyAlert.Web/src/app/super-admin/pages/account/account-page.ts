import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';

@Component({
  selector: 'fa-super-admin-account-page',
  standalone: false,
  template: `
    <div class="page narrow">
      <div class="page-header">
        <div>
          <h1>Mon compte</h1>
          <p>{{ auth.me()?.email }}</p>
        </div>
      </div>
      <section class="card">
        <h2>Mot de passe</h2>
        <fa-change-password />
      </section>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SuperAdminAccountPage {
  protected readonly auth = inject(AuthService);
}
