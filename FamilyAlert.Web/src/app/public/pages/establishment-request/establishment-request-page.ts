import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ApiClient } from '../../../core/api/api-client';
import { Task } from '../../../core/api/task';
import { establishmentControls } from '../../../shared/components/establishment-fields';
import { readyToSend } from '../../../shared/forms';

@Component({
  selector: 'fa-establishment-request-page',
  standalone: false,
  templateUrl: './establishment-request-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentRequestPage {
  private readonly api = inject(ApiClient);
  private readonly forms = inject(NonNullableFormBuilder);

  protected readonly sending = new Task();
  protected readonly isSent = signal(false);
  protected readonly form = this.forms.group({
    ...establishmentControls(this.forms),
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
