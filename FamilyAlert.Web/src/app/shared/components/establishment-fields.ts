import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, NonNullableFormBuilder, Validators } from '@angular/forms';
import { ESTABLISHMENT_TYPES, optionsOf, REGIONS } from '../establishment-labels';
import { EMAIL, NAME, PHONE } from '../forms';

/** Champs d'un nouvel établissement et du responsable de son compte, aux noms attendus par l'API. */
export function establishmentControls(forms: NonNullableFormBuilder) {
  return {
    name: forms.control('', [
      Validators.required,
      Validators.minLength(3),
      Validators.maxLength(150),
    ]),
    type: forms.control('', Validators.required),
    region: forms.control('', Validators.required),
    city: forms.control('', [
      Validators.required,
      Validators.minLength(2),
      Validators.maxLength(100),
    ]),
    address: forms.control('', Validators.maxLength(250)),
    phone: forms.control('', PHONE),
    email: forms.control('', EMAIL),
    applicant_name: forms.control('', NAME),
    applicant_phone: forms.control('', PHONE),
    applicant_email: forms.control('', EMAIL),
  };
}

type EstablishmentControls = Record<
  keyof ReturnType<typeof establishmentControls>,
  FormControl<string>
>;

/** Les deux blocs du formulaire d'un établissement : inscription publique, ou ajout par le superadmin. */
@Component({
  selector: 'fa-establishment-fields',
  standalone: false,
  templateUrl: './establishment-fields.html',
  styleUrl: './establishment-fields.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentFields {
  readonly controls = input.required<EstablishmentControls>();
  protected readonly types = optionsOf(ESTABLISHMENT_TYPES);
  protected readonly regions = optionsOf(REGIONS);
}
