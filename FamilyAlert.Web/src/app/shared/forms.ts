import { AbstractControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';

export const PASSWORD_MIN = 10;

/** Même règle que le serveur : numéro camerounais de 9 chiffres, ou format international. */
export function phoneValidator(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value.replace(/[\s.\-()]/g, '');
  return value === '' || /^[26]\d{8}$/.test(value) || /^(\+|00)[1-9]\d{7,14}$/.test(value)
    ? null
    : { phone: true };
}

export const EMAIL = [Validators.required, Validators.email, Validators.maxLength(254)];
export const PHONE = [Validators.required, phoneValidator];
export const NAME = [Validators.required, Validators.minLength(2), Validators.maxLength(120)];
export const NEW_PASSWORD = [
  Validators.required,
  Validators.minLength(PASSWORD_MIN),
  Validators.maxLength(128),
];

/** Vrai si le formulaire peut partir. Sinon, montre les erreurs et place le curseur sur la première. */
export function readyToSend(form: FormGroup, event?: Event): boolean {
  if (form.valid) {
    return true;
  }

  form.markAllAsTouched();
  (event?.target as HTMLElement | null)
    ?.querySelector<HTMLElement>('input.ng-invalid, select.ng-invalid, textarea.ng-invalid')
    ?.focus();
  return false;
}
