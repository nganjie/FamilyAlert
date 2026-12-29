import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';

export interface ChartPoint {
  /** Libellé court, sous l'axe. */
  short: string;
  label: string;
  value: number;
}

const STEPS = [1, 2, 5, 10];

/** Plus petit nombre rond, pair ou non, au-dessus de la valeur. */
function niceMax(value: number): number {
  const power = 10 ** Math.floor(Math.log10(Math.max(value, 1)));
  return Math.max(
    4,
    STEPS.map((s) => s * power).find((n) => n >= value)!,
  );
}

/** Évolution d'une seule mesure. Les mêmes valeurs se lisent dans un tableau. */
@Component({
  selector: 'fa-column-chart',
  standalone: false,
  templateUrl: './column-chart.html',
  styleUrl: './column-chart.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ColumnChart {
  readonly points = input.required<ChartPoint[]>();
  /** Nom de la mesure, au pluriel. */
  readonly unit = input.required<string>();

  protected readonly active = signal<number | null>(null);
  protected readonly max = computed(() => niceMax(Math.max(...this.points().map((p) => p.value))));
  protected readonly ticks = computed(() => [this.max(), this.max() / 2, 0]);
  /** Premier, milieu et dernier : tous les libellés ne tiennent pas sur un téléphone. */
  protected readonly marks = computed(() => {
    const points = this.points();
    return [points[0], points[Math.floor(points.length / 2)], points[points.length - 1]].map(
      (p) => p.short,
    );
  });
  protected readonly tip = computed(() => {
    const index = this.active();
    const point = index === null ? undefined : this.points()[index];
    return point && { ...point, left: ((index! + 0.5) / this.points().length) * 100 };
  });
}
