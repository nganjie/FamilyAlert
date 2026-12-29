import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ApiClient } from '../../../core/api/api-client';
import { Task } from '../../../core/api/task';
import { ESTABLISHMENT_TYPES, optionsOf, REGIONS } from '../../../shared/establishment-labels';
import { EMAIL, NAME, PHONE, readyToSend } from '../../../shared/forms';

@Component({
  selector: 'fa-establishment-request-page',
  standalone: false,
  templateUrl: './establishment-request-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentRequestPage {
  private readonly api = inject(ApiClient);

  protected readonly types = optionsOf(ESTABLISHMENT_TYPES);
  protected readonly regions = optionsOf(REGIONS);
  protected readonly sending = new Task();
  protected readonly isSent = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(150)]],
    type: ['', Validators.required],
    region: ['', Validators.required],
    city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    address: ['', Validators.maxLength(250)],
    phone: ['', PHONE],
    email: ['', EMAIL],
    applicant_name: ['', NAME],
    applicant_phone: ['', PHONE],
    applicant_email: ['', EMAIL],
    website: [''],
  });

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const body = this.form.getRawValue();
    this.isSent.set(
      await this.sending.run(() => this.api.post('/public/establishment-requests', body)),
    );
  }
}
