import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'fa-super-admin-home-page',
  standalone: false,
  template: `
    <main>
      <h1>Administration de la plateforme</h1>
      <p>Cet espace est en cours de construction.</p>
    </main>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SuperAdminHomePage {}
