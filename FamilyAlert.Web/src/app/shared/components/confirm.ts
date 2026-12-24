import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
} from '@angular/core';

/** Question avant une action qui a des conséquences. Affichée à la place du bouton qui l'a ouverte. */
@Component({
  selector: 'fa-confirm',
  standalone: false,
  template: `
    <p tabindex="-1">{{ question() }}</p>
    <ng-content />
    <div class="actions">
      <button type="button" [disabled]="isBusy()" (click)="confirmed.emit()">{{ action() }}</button>
      <button type="button" class="quiet" [disabled]="isBusy()" (click)="cancelled.emit()">
        Annuler
      </button>
    </div>
  `,
  host: { class: 'panel', role: 'group', '[attr.aria-label]': 'action()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Confirm {
  readonly question = input.required<string>();
  readonly action = input.required<string>();
  readonly isBusy = input(false);
  readonly confirmed = output();
  readonly cancelled = output();

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef);
    afterNextRender(() => host.nativeElement.querySelector('p')?.focus());
  }
}
