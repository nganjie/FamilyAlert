import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../toast-service';

/** Affiche les annonces de `ToastService`. La zone reste en place, sinon un lecteur d'écran ne la lit pas. */
@Component({
  selector: 'fa-toast',
  standalone: false,
  template: `
    <div role="status">
      @if (toast.text(); as text) {
        <p><svg faIcon="circle-check"></svg>{{ text }}</p>
      }
    </div>
  `,
  styleUrl: './toast.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Toast {
  protected readonly toast = inject(ToastService);
}
