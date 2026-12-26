import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Erreur d'une action, affichée près du bouton et annoncée aussitôt. */
@Component({
  selector: 'fa-error',
  standalone: false,
  template: `<svg faIcon="triangle-alert"></svg>
    <p>{{ text() }}</p>`,
  host: { class: 'message', 'data-tone': 'danger', role: 'alert' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ErrorMessage {
  readonly text = input.required<string>();
}
