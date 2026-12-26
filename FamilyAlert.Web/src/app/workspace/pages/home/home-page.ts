import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';

/** Accès aux pages qui existent. Les chiffres et les dossiers arriveront avec leurs fonctionnalités. */
@Component({
  selector: 'fa-workspace-home-page',
  standalone: false,
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Bonjour {{ auth.me()?.name }}</h1>
          <p>{{ auth.me()?.establishment_name }}</p>
        </div>
      </div>
      <ul>
        @for (link of links(); track link.path) {
          <li>
            <a [routerLink]="link.path">
              <span class="icon-tile" [attr.data-tone]="link.tone">
                <svg [faIcon]="link.icon"></svg>
              </span>
              <span>
                <strong>{{ link.label }}</strong>
                <small>{{ link.detail }}</small>
              </span>
              <svg faIcon="chevron-right"></svg>
            </a>
          </li>
        }
      </ul>
    </div>
  `,
  styleUrl: './home-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WorkspaceHomePage {
  protected readonly auth = inject(AuthService);
  protected readonly links = computed(() => [
    ...(this.auth.can('administer')
      ? [
          {
            path: '/espace/reglages/utilisateurs',
            label: 'Utilisateurs',
            detail: 'Ajouter une personne, changer ses rôles',
            icon: 'users-round' as const,
            tone: 'teal',
          },
          {
            path: '/espace/reglages/roles',
            label: 'Rôles',
            detail: 'Choisir ce que chacun peut faire',
            icon: 'shield-check' as const,
            tone: 'sky',
          },
          {
            path: '/espace/reglages/types-de-cas',
            label: 'Types de cas',
            detail: 'Choisir les situations, les informations et le texte des avis',
            icon: 'clipboard-list' as const,
            tone: 'amber',
          },
          {
            path: '/espace/reglages/etablissement',
            label: 'Établissement',
            detail: 'Téléphone, e-mail et adresse officiels',
            icon: 'hospital' as const,
            tone: 'coral',
          },
        ]
      : []),
    {
      path: '/espace/mon-compte',
      label: 'Mon compte',
      detail: 'Coordonnées et mot de passe',
      icon: 'user-round' as const,
      tone: 'neutral',
    },
  ]);
}
