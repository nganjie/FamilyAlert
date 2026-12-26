import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Task } from '../../core/api/task';

/** Chargement ou erreur d'un contenu. N'affiche rien quand il est là. */
@Component({
  selector: 'fa-page-state',
  standalone: false,
  template: `
    @if (task().error(); as message) {
      <div class="message" data-tone="danger" role="alert">
        <svg faIcon="triangle-alert"></svg>
        <div>
          <p>{{ message }}</p>
          <button type="button" class="btn btn-secondary" (click)="retry.emit()">
            <svg faIcon="refresh-cw"></svg>Réessayer
          </button>
        </div>
      </div>
    } @else if (task().running() && task().value() === null) {
      <p class="loading" role="status">Chargement…</p>
    }
  `,
  styleUrl: './page-state.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageState {
  readonly task = input.required<Task<unknown>>();
  readonly retry = output();
}
