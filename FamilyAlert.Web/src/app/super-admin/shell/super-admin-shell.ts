import { ChangeDetectionStrategy, Component } from '@angular/core';
import { NavItem } from '../../shared/components/space-shell';

@Component({
  selector: 'fa-super-admin-shell',
  standalone: false,
  template: `<fa-space-shell heading="Administration de la plateforme" [items]="items" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SuperAdminShell {
  protected readonly items: NavItem[] = [
    { path: '/superadmin/etablissements', label: 'Établissements' },
    { path: '/superadmin/mon-compte', label: 'Mon compte' },
  ];
}
