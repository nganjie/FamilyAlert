import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth-service';
import { NavItem } from '../../shared/components/space-shell';
import { ToDoService } from '../data-access/to-do-service';

@Component({
  selector: 'fa-workspace-shell',
  standalone: false,
  template: `<fa-space-shell
    [heading]="heading()"
    [items]="items()"
    accountPath="/espace/mon-compte"
  />`,
  host: { '(document:visibilitychange)': 'refresh()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WorkspaceShell {
  private readonly auth = inject(AuthService);
  private readonly toDo = inject(ToDoService);

  protected readonly heading = computed(() => this.auth.me()?.establishment_name ?? '');
  protected readonly items = computed<NavItem[]>(() => [
    {
      path: '/espace',
      label: 'Accueil',
      icon: 'house' as const,
      exact: true,
      count: this.toDo.count(),
    },
    ...(this.auth.can('read_cases')
      ? [
          { path: '/espace/dossiers', label: 'Dossiers', icon: 'folder-open' as const },
          {
            path: '/espace/appels',
            label: 'Appels',
            icon: 'phone' as const,
            count: this.toDo.calls(),
          },
        ]
      : []),
    ...(this.auth.can('review_matches')
      ? [
          {
            path: '/espace/pistes',
            label: 'Pistes',
            icon: 'search' as const,
            count: this.toDo.matches(),
          },
        ]
      : []),
    ...(this.auth.can('read_cases') || this.auth.can('administer')
      ? [{ path: '/espace/resultats', label: 'Résultats', icon: 'chart-column' as const }]
      : []),
    ...(this.auth.can('administer')
      ? [{ path: '/espace/reglages', label: 'Réglages', icon: 'settings' as const }]
      : []),
  ]);

  constructor() {
    this.toDo.loading.reset();
    this.refresh();
  }

  /** Au retour sur l'onglet, un collègue a peut-être déjà traité un avis. */
  protected refresh(): void {
    if (!document.hidden && this.auth.can('read_cases')) {
      void this.toDo.refresh();
    }
  }
}
