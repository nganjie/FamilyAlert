import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { Task } from '../../../core/api/task';
import { ToastService } from '../../../shared/toast-service';
import { CaseDetail } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { ToDoService } from '../../data-access/to-do-service';

/** Avis en ligne sans retour ni action depuis longtemps : le confirmer, ou clôturer le dossier plus bas. */
@Component({
  selector: 'fa-case-quiet',
  standalone: false,
  template: `
    @if (isQuiet()) {
      <div class="message" data-tone="amber">
        <svg faIcon="clock"></svg>
        <div>
          <p>
            Aucune nouvelle depuis un moment. Si l'avis n'est plus utile, clôturez le dossier.
            Sinon, vous pouvez le diffuser de nouveau.
          </p>
          @if (acting.error(); as message) {
            <fa-error [text]="message" />
          }
          <button
            type="button"
            class="btn btn-secondary"
            [disabled]="acting.running()"
            [attr.aria-busy]="acting.running()"
            (click)="confirm()"
          >
            <svg faIcon="check"></svg>Toujours d'actualité
          </button>
        </div>
      </div>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseQuiet {
  private readonly api = inject(CasesApi);
  private readonly toast = inject(ToastService);
  private readonly toDo = inject(ToDoService);

  readonly detail = input.required<CaseDetail>();
  readonly confirmed = output();

  protected readonly acting = new Task();
  /** L'API ne donne cette liste qu'à qui peut clôturer. */
  protected readonly isQuiet = computed(
    () => this.toDo.loading.value()?.quiet.cases.some((c) => c.id === this.detail().id) ?? false,
  );

  protected async confirm(): Promise<void> {
    if (await this.acting.run(() => this.api.confirmCurrent(this.detail().id))) {
      this.toast.show("L'avis reste en ligne.");
      this.confirmed.emit();
      void this.toDo.refresh();
    }
  }
}
