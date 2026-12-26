import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';

@Component({
  selector: 'fa-settings-page',
  standalone: false,
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Réglages</h1>
          <p>{{ auth.me()?.establishment_name }}</p>
        </div>
      </div>
      <div class="columns">
        <nav aria-label="Réglages">
          @for (item of items; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="is-current" ariaCurrentWhenActive="page">
              <svg [faIcon]="item.icon"></svg>{{ item.label }}
            </a>
          }
        </nav>
        <div><router-outlet /></div>
      </div>
    </div>
  `,
  styleUrl: './settings-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsPage {
  protected readonly auth = inject(AuthService);
  protected readonly items = [
    { path: 'utilisateurs', label: 'Utilisateurs', icon: 'users-round' as const },
    { path: 'roles', label: 'Rôles', icon: 'shield-check' as const },
    { path: 'types-de-cas', label: 'Types de cas', icon: 'clipboard-list' as const },
    { path: 'medias', label: 'Médias', icon: 'radio' as const },
    { path: 'etablissement', label: 'Établissement', icon: 'hospital' as const },
    { path: 'journal', label: 'Journal', icon: 'history' as const },
  ];
}
