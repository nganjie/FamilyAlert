import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth-service';
import { NavItem } from '../../shared/components/space-shell';

@Component({
  selector: 'fa-workspace-shell',
  standalone: false,
  template: `<fa-space-shell [heading]="heading()" [items]="items()" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WorkspaceShell {
  private readonly auth = inject(AuthService);

  protected readonly heading = computed(() => this.auth.me()?.establishment_name ?? '');
  protected readonly items = computed<NavItem[]>(() => [
    { path: '/espace', label: 'Accueil', exact: true },
    ...(this.auth.can('administer') ? [{ path: '/espace/reglages', label: 'Réglages' }] : []),
    { path: '/espace/mon-compte', label: 'Mon compte' },
  ]);
}
