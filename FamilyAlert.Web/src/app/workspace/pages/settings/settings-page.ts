import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'fa-settings-page',
  standalone: false,
  template: `
    <main class="wide">
      <h1>Réglages</h1>
      <nav class="tabs" aria-label="Réglages">
        <a routerLink="utilisateurs" routerLinkActive="current" ariaCurrentWhenActive="page"
          >Utilisateurs</a
        >
        <a routerLink="roles" routerLinkActive="current" ariaCurrentWhenActive="page">Rôles</a>
        <a routerLink="etablissement" routerLinkActive="current" ariaCurrentWhenActive="page"
          >Établissement</a
        >
      </nav>
      <router-outlet />
    </main>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsPage {}
