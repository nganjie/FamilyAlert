import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Cadre des pages de connexion : une carte sur fond vert. */
@Component({
  selector: 'fa-account-shell',
  standalone: false,
  template: `
    <fa-skip-link />
    <div class="box">
      <a class="home" routerLink="/" aria-label="FamilyAlert, accueil"><fa-brand /></a>
      <main faMain><router-outlet /></main>
    </div>
    <p>
      Votre établissement n'a pas encore de compte ?
      <a class="with-icon" routerLink="/inscrire-un-etablissement">Inscrire un établissement</a>
    </p>
  `,
  styleUrl: './account-shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountShell {}
