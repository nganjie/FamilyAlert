import {
  afterRenderEffect,
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  input,
} from '@angular/core';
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
  days: 'Commencez par 0, puis des jours croissants séparés par des virgules.',
  min: 'Ce nombre est trop petit.',
  max: 'Ce nombre est trop grand.',
};

/** Libellé, aide et erreur d'un champ. Le champ lui-même est placé à l'intérieur, avec le même identifiant. */
@Component({
  selector: 'fa-field',
  standalone: false,
  template: `
    <label [attr.for]="for()">
      {{ label() }}
      @if (isOptional()) {
        <span class="optional">Facultatif</span>
      }
    </label>
    @if (hint(); as text) {
      <p class="hint" [id]="for() + '-hint'">{{ text }}</p>
    }
    <ng-content />
    @if (error(); as text) {
      <p class="field-error" role="alert" [id]="for() + '-error'">
        <svg faIcon="circle-alert"></svg>{{ text }}
      </p>
    }
  `,
  host: { class: 'field' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Field {
  readonly for = input.required<string>();
  readonly label = input.required<string>();
  readonly hint = input<string>();
  readonly isOptional = input(false, { transform: booleanAttribute });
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

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    // L'aide et l'erreur sont lues avec le champ, pas seulement affichées à côté.
    afterRenderEffect({
      write: () => {
        const target = host.querySelector(`#${this.for()}`);
        const parts = [
          ...(this.hint() ? [`${this.for()}-hint`] : []),
          ...(this.error() ? [`${this.for()}-error`] : []),
        ];
        if (parts.length > 0) {
          target?.setAttribute('aria-describedby', parts.join(' '));
        } else {
          target?.removeAttribute('aria-describedby');
        }

        if (this.error()) {
          target?.setAttribute('aria-invalid', 'true');
        } else {
          target?.removeAttribute('aria-invalid');
        }
      },
    });
  }
}
