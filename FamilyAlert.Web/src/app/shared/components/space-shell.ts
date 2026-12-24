import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { AuthService } from '../../core/auth/auth-service';
import { InactivityService } from '../../core/auth/inactivity-service';

export interface NavItem {
  path: string;
  label: string;
  exact?: boolean;
}

/** Cadre d'un espace connecté : menu, déconnexion et avertissement avant la fin de la session. */
@Component({
  selector: 'fa-space-shell',
  standalone: false,
  template: `
    <header class="top">
      <strong>{{ heading() }}</strong>
      <nav aria-label="Menu principal">
        @for (item of items(); track item.path) {
          <a
            [routerLink]="item.path"
            routerLinkActive="current"
            ariaCurrentWhenActive="page"
            [routerLinkActiveOptions]="{ exact: item.exact ?? false }"
            >{{ item.label }}</a
          >
        }
        <button type="button" class="quiet" (click)="auth.logout()">Se déconnecter</button>
      </nav>
    </header>
    @if (inactivity.isEnding()) {
      <div class="notice" role="alert">
        @if (inactivity.isFinal()) {
          <p>
            Votre session se termine dans moins de 2 minutes. Enregistrez votre travail, puis
            reconnectez-vous.
          </p>
        } @else {
          <p>Sans action de votre part, vous serez déconnecté dans moins de 2 minutes.</p>
          <button type="button" (click)="inactivity.stay()">Rester connecté</button>
        }
      </div>
    }
    <router-outlet />
  `,
  providers: [InactivityService],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SpaceShell {
  protected readonly auth = inject(AuthService);
  protected readonly inactivity = inject(InactivityService);

  readonly heading = input.required<string>();
  readonly items = input.required<NavItem[]>();
}
