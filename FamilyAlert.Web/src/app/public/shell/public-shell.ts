import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { NavigationStart, Router } from '@angular/router';

/** Cadre du site public : en-tête, menu repliable sur mobile, pied de page. */
@Component({
  selector: 'fa-public-shell',
  standalone: false,
  template: `
    <fa-skip-link />
    <header>
      <div>
        <a class="home" routerLink="/" aria-label="FamilyAlert, accueil"><fa-brand /></a>
        <button
          type="button"
          class="btn btn-secondary"
          aria-controls="menu-public"
          [attr.aria-label]="isOpen() ? 'Fermer le menu' : 'Ouvrir le menu'"
          [attr.aria-expanded]="isOpen()"
          (click)="isOpen.set(!isOpen())"
        >
          @if (isOpen()) {
            <svg faIcon="x"></svg>
          } @else {
            <svg faIcon="menu"></svg>
          }
        </button>
        <nav id="menu-public" aria-label="Menu principal" [class.is-open]="isOpen()">
          <a
            routerLink="/"
            routerLinkActive="is-current"
            ariaCurrentWhenActive="page"
            [routerLinkActiveOptions]="{
              paths: 'exact',
              queryParams: 'ignored',
              fragment: 'ignored',
              matrixParams: 'ignored',
            }"
            ><svg faIcon="search"></svg>Avis en cours</a
          >
          <a
            routerLink="/inscrire-un-etablissement"
            routerLinkActive="is-current"
            ariaCurrentWhenActive="page"
            >Inscrire un établissement</a
          >
          <a routerLink="/connexion"><svg faIcon="hospital"></svg>Espace établissement</a>
        </nav>
      </div>
    </header>
    <main faMain><router-outlet /></main>
    <footer>
      <p>FamilyAlert, les avis des hôpitaux pour retrouver un proche.</p>
    </footer>
    <fa-toast />
  `,
  styleUrl: './public-shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicShell {
  protected readonly isOpen = signal(false);

  constructor() {
    const subscription = inject(Router).events.subscribe((event) => {
      if (event instanceof NavigationStart) {
        this.isOpen.set(false);
      }
    });
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }
}
