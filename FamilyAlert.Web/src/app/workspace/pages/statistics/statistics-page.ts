import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import {
  chartPoints,
  PERIODS,
  readableDuration,
  StatisticsPeriod,
} from '../../../shared/statistics';
import { REASON_LABELS } from '../../data-access/case-types';
import { Statistics, StatisticsApi } from '../../data-access/statistics-api';

interface Shown {
  period: StatisticsPeriod;
  data: Statistics;
}

/** Ce que les avis ont donné, et ce qui prend du temps. Aucun nom de personne. */
@Component({
  selector: 'fa-statistics-page',
  standalone: false,
  templateUrl: './statistics-page.html',
  styleUrl: './statistics-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatisticsPage {
  private readonly api = inject(StatisticsApi);
  private request = 0;

  protected readonly auth = inject(AuthService);
  protected readonly periods = PERIODS;
  protected readonly duration = readableDuration;
  protected readonly period = signal<StatisticsPeriod>('month');
  protected readonly loading = new Task<Shown>();

  protected readonly closed = computed(
    () => this.loading.value()?.data.closures.reduce((sum, c) => sum + c.count, 0) ?? 0,
  );
  protected readonly perCase = computed(() => {
    const { feedback_received, cases_online } = this.loading.value()!.data;
    return cases_online === 0 ? null : feedback_received / cases_online;
  });
  protected readonly points = computed(() => {
    const { data, period } = this.loading.value()!;
    return chartPoints(data.trend, period);
  });
  protected readonly closures = computed(() =>
    this.loading.value()!.data.closures.map((c) => ({
      label: REASON_LABELS[c.reason],
      value: c.count,
    })),
  );
  protected readonly top = computed(() =>
    this.loading.value()!.data.top_releases.map((t) => ({
      label: t.reference,
      value: t.views,
      detail: t.shares > 0 ? `${t.shares} ${t.shares > 1 ? 'partages' : 'partage'}` : undefined,
      link: this.auth.can('read_cases') ? `/espace/dossiers/${t.case_id}` : null,
    })),
  );

  constructor() {
    void this.load();
  }

  protected choose(period: StatisticsPeriod): void {
    this.period.set(period);
    void this.load();
  }

  protected async load(): Promise<void> {
    const period = this.period();
    const request = ++this.request;
    await this.loading.run(async () => {
      const data = await this.api.get(period);
      // Une réponse tardive ne remplace pas la période choisie depuis.
      return request === this.request ? { period, data } : this.loading.value()!;
    });
  }
}
