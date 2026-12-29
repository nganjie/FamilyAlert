import { ChangeDetectionStrategy, Component } from '@angular/core';
import { NavItem } from '../../shared/components/space-shell';

@Component({
  selector: 'fa-super-admin-shell',
  standalone: false,
  template: `<fa-space-shell
    heading="Administration de la plateforme"
    [items]="items"
    accountPath="/superadmin/mon-compte"
    badge="Superadmin"
  />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SuperAdminShell {
  protected readonly items: NavItem[] = [
    { path: '/superadmin/etablissements', label: 'Établissements', icon: 'building-2' as const },
    { path: '/superadmin/recherches', label: 'Recherches', icon: 'search' as const },
    { path: '/superadmin/chiffres', label: 'Chiffres', icon: 'chart-column' as const },
  ];
}
