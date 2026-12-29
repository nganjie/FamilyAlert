import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'fa-root',
  standalone: false,
  template: '<router-outlet />',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {}
