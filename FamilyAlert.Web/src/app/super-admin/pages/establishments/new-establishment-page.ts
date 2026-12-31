import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { establishmentControls } from '../../../shared/components/establishment-fields';
import { readyToSend } from '../../../shared/forms';
import { EstablishmentsApi } from '../../data-access/establishments-api';
import { CreatedEstablishmentDto } from '../../data-access/models';

@Component({
  selector: 'fa-new-establishment-page',
  standalone: false,
  templateUrl: './new-establishment-page.html',
  styleUrl: './new-establishment-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewEstablishmentPage {
  private readonly api = inject(EstablishmentsApi);
  private readonly forms = inject(NonNullableFormBuilder);

  protected readonly creating = new Task<CreatedEstablishmentDto>();
  protected readonly form = this.forms.group(establishmentControls(this.forms));
  protected readonly isVerified = this.forms.control(false, Validators.requiredTrue);

  protected async submit(event: Event): Promise<void> {
    if (readyToSend(this.form, event) && this.isVerified.value) {
      await this.creating.run(() => this.api.create(this.form.getRawValue()));
    }
  }
}
