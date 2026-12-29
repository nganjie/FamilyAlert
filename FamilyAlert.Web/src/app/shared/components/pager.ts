import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { PageMeta } from '../page';

/** Pages d'une liste. Rien ne s'affiche s'il n'y en a qu'une. */
@Component({
  selector: 'fa-pager',
  standalone: false,
  template: `
    @if (meta().total > meta().limit) {
      <nav class="actions pages" aria-label="Pages">
        <button
          type="button"
          class="btn btn-secondary"
          [disabled]="meta().offset === 0"
          (click)="moved.emit(previous())"
        >
          <svg faIcon="chevron-left"></svg>Précédents
        </button>
        <span>{{ meta().offset + 1 }} à {{ last() }} sur {{ meta().total }}</span>
        <button
          type="button"
          class="btn btn-secondary"
          [disabled]="last() === meta().total"
          (click)="moved.emit(meta().offset + meta().limit)"
        >
          Suivants<svg faIcon="chevron-right"></svg>
        </button>
      </nav>
    }
  `,
  styles: '.pages { justify-content: space-between; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Pager {
  readonly meta = input.required<PageMeta>();
  /** Position de la première ligne à lire. */
  readonly moved = output<number>();

  protected readonly last = computed(() =>
    Math.min(this.meta().offset + this.meta().limit, this.meta().total),
  );
  protected readonly previous = computed(() => Math.max(this.meta().offset - this.meta().limit, 0));
}
