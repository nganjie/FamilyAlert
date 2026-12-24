import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'fa-workspace-home-page',
  standalone: false,
  template: `
    <main>
      <h1>Espace établissement</h1>
      <p>Cet espace est en cours de construction.</p>
    </main>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WorkspaceHomePage {}
