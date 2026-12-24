import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';

export interface ActivationDto {
  account_id: string;
  activation_link: string;
  email_sent: boolean;
}

/** Lien d'activation, montré une seule fois à celui qui a créé le compte. */
@Component({
  selector: 'fa-activation-link',
  standalone: false,
  template: `
    @if (activation().email_sent) {
      <p>Un e-mail avec un lien d'activation vient d'être envoyé. Il est valable 72 heures.</p>
    } @else {
      <p>
        <strong>L'e-mail n'a pas pu être envoyé.</strong> Transmettez vous-même le lien ci-dessous.
      </p>
    }
    <label [attr.for]="'link-' + activation().account_id">
      Lien personnel, à ne donner qu'à cette personne. Il ne sera plus affiché.
    </label>
    <div class="with-button">
      <input
        [id]="'link-' + activation().account_id"
        readonly
        [value]="activation().activation_link"
      />
      <button type="button" (click)="copy()">{{ isCopied() ? 'Copié' : 'Copier' }}</button>
    </div>
  `,
  host: { class: 'panel', role: 'status' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActivationLink {
  readonly activation = input.required<ActivationDto>();
  protected readonly isCopied = signal(false);

  protected async copy(): Promise<void> {
    await navigator.clipboard.writeText(this.activation().activation_link);
    this.isCopied.set(true);
  }
}
