import {
  afterNextRender,
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';

let count = 0;

/** Question avant une action qui a des conséquences. Le navigateur retient le focus et masque le reste de la page. */
@Component({
  selector: 'fa-confirm',
  standalone: false,
  template: `
    <dialog #dialog [attr.aria-labelledby]="questionId" (cancel)="onEscape($event)">
      <p tabindex="-1" #text [id]="questionId">{{ question() }}</p>
      <ng-content />
      <div class="buttons">
        <button
          type="button"
          class="btn"
          [class.btn-danger]="isDanger()"
          [disabled]="isBusy()"
          [attr.aria-busy]="isBusy()"
          (click)="confirmed.emit()"
        >
          {{ action() }}
        </button>
        <button
          type="button"
          class="btn btn-secondary"
          [disabled]="isBusy()"
          (click)="cancelled.emit()"
        >
          Annuler
        </button>
      </div>
    </dialog>
  `,
  styleUrl: './confirm.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Confirm {
  readonly question = input.required<string>();
  readonly action = input.required<string>();
  /** L'action coupe un accès ou refuse une demande. */
  readonly isDanger = input(false, { transform: booleanAttribute });
  readonly isBusy = input(false);
  readonly confirmed = output();
  readonly cancelled = output();

  protected readonly questionId = `confirm-${++count}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly questionText = viewChild.required<ElementRef<HTMLElement>>('text');

  constructor() {
    const opener = document.activeElement as HTMLElement | null;
    let dialog: HTMLDialogElement | null = null;
    afterNextRender(() => {
      dialog = this.dialog().nativeElement;
      dialog.showModal();
      this.questionText().nativeElement.focus();
    });
    inject(DestroyRef).onDestroy(() => {
      dialog?.close();
      opener?.focus();
    });
  }

  protected onEscape(event: Event): void {
    // La fermeture passe par l'écran, qui retire la fenêtre.
    event.preventDefault();
    if (!this.isBusy()) {
      this.cancelled.emit();
    }
  }
}
