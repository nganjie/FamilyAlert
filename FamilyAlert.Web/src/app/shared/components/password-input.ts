import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { FormControl } from '@angular/forms';

/** Mot de passe avec son libellé et un bouton pour le relire. */
@Component({
  selector: 'fa-password-input',
  standalone: false,
  template: `
    <fa-field [for]="inputId()" [label]="label()" [hint]="hint()" [control]="control()">
      <div class="with-button">
        <input
          [id]="inputId()"
          [type]="isVisible() ? 'text' : 'password'"
          [formControl]="control()"
          [attr.autocomplete]="autocomplete()"
          autocapitalize="none"
          spellcheck="false"
        />
        <button
          type="button"
          [attr.aria-pressed]="isVisible()"
          (click)="isVisible.set(!isVisible())"
        >
          {{ isVisible() ? 'Masquer' : 'Afficher' }}
        </button>
      </div>
    </fa-field>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasswordInput {
  /** Pas `id` : l'attribut resterait aussi sur le composant, et le libellé viserait le mauvais élément. */
  readonly inputId = input.required<string>();
  readonly label = input.required<string>();
  readonly hint = input<string>();
  readonly autocomplete = input<'current-password' | 'new-password'>('new-password');
  readonly control = input.required<FormControl<string>>();

  protected readonly isVisible = signal(false);
}
