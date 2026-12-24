import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl } from '@angular/forms';
import { map, startWith, switchMap } from 'rxjs';
import { PASSWORD_MIN } from '../forms';

const MESSAGES: Record<string, string> = {
  required: 'Ce champ est obligatoire.',
  email: 'Écrivez une adresse complète, par exemple nom@exemple.cm.',
  phone: 'Écrivez un numéro à 9 chiffres, par exemple 6 99 99 99 99.',
  pattern: 'Le code contient 6 chiffres.',
  maxlength: 'Ce texte est trop long.',
};

/** Libellé, aide et erreur d'un champ. Le champ lui-même est placé à l'intérieur, avec le même identifiant. */
@Component({
  selector: 'fa-field',
  standalone: false,
  template: `
    <label [attr.for]="for()">{{ label() }}</label>
    @if (hint(); as text) {
      <p class="hint">{{ text }}</p>
    }
    <ng-content />
    @if (error(); as text) {
      <p class="field-error" role="alert">{{ text }}</p>
    }
  `,
  host: { class: 'field' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Field {
  readonly for = input.required<string>();
  readonly label = input.required<string>();
  readonly hint = input<string>();
  readonly control = input.required<AbstractControl>();

  private readonly state = toSignal(
    toObservable(this.control).pipe(
      switchMap((control) =>
        control.events.pipe(
          startWith(null),
          map(() => ({ touched: control.touched, errors: control.errors })),
        ),
      ),
    ),
  );

  protected readonly error = computed(() => {
    const state = this.state();
    if (!state?.touched || !state.errors) {
      return null;
    }

    const key = Object.keys(state.errors)[0];
    return key === 'minlength'
      ? `Écrivez au moins ${(state.errors[key] as { requiredLength?: number }).requiredLength ?? PASSWORD_MIN} caractères.`
      : (MESSAGES[key] ?? "Cette valeur n'est pas valable.");
  });
}
