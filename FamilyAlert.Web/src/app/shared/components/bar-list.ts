import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface Bar {
  label: string;
  value: number;
  /** Page à ouvrir, si la personne y a accès. */
  link?: string | null;
  detail?: string;
}

/** Comparaison de quelques valeurs, écrites à côté de leur barre. */
@Component({
  selector: 'fa-bar-list',
  standalone: false,
  template: `
    <ul>
      @for (bar of bars(); track bar.label) {
        <li>
          <span class="label">
            @if (bar.link) {
              <a [routerLink]="bar.link">{{ bar.label }}</a>
            } @else {
              {{ bar.label }}
            }
            @if (bar.detail) {
              <small>{{ bar.detail }}</small>
            }
          </span>
          <strong>{{ bar.value | number }}</strong>
          <span class="track" aria-hidden="true">
            <span class="bar" [style.width.%]="(bar.value / max()) * 100"></span>
          </span>
        </li>
      }
    </ul>
  `,
  styleUrl: './bar-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarList {
  readonly bars = input.required<Bar[]>();

  protected readonly max = computed(() => Math.max(1, ...this.bars().map((b) => b.value)));
}
