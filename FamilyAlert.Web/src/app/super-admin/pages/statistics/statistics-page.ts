import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Task } from '../../../core/api/task';
import { PERIODS, StatisticsPeriod } from '../../../shared/statistics';
import { IconName } from '../../../shared/icons';
import { Tone } from '../../../shared/tone';
import { PlatformStatistics, PlatformStatisticsApi } from '../../data-access/statistics-api';

interface Figure {
  label: string;
  value: number;
  detail?: string;
  icon: IconName;
  tone: Tone;
}

/** Totaux de tous les établissements, sans détail par établissement. */
@Component({
  selector: 'fa-platform-statistics-page',
  standalone: false,
  template: `
    <div class="page">
      <h1>Chiffres</h1>
      <fa-page-state [task]="loading" (retry)="load()" />
      @if (loading.value()) {
        @for (group of groups(); track group.title) {
          <section class="stack">
            <div class="page-header">
              <h2>{{ group.title }}</h2>
              @if ($last) {
                <fieldset class="segmented" aria-label="Période">
                  @for (choice of periods; track choice.value) {
                    <label>
                      <input
                        type="radio"
                        name="period"
                        [checked]="period() === choice.value"
                        (change)="choose(choice.value)"
                      />
                      {{ choice.label }}
                    </label>
                  }
                </fieldset>
              }
            </div>
            <ul class="stats">
              @for (item of group.items; track item.label) {
                <li class="stat">
                  <strong>{{ item.value | number }}</strong>
                  <span class="icon-tile" [attr.data-tone]="item.tone">
                    <svg [faIcon]="item.icon"></svg>
                  </span>
                  <span>
                    {{ item.label }}
                    @if (item.detail) {
                      <small>{{ item.detail }}</small>
                    }
                  </span>
                </li>
              }
            </ul>
          </section>
        }
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlatformStatisticsPage {
  private readonly api = inject(PlatformStatisticsApi);
  private request = 0;

  protected readonly periods = PERIODS;
  protected readonly period = signal<StatisticsPeriod>('month');
  protected readonly loading = new Task<PlatformStatistics>();
  protected readonly groups = computed<{ title: string; items: Figure[] }[]>(() => {
    const data = this.loading.value()!;
    const { shares, views } = data.audience;
    return [
      {
        title: "Aujourd'hui",
        items: [
          {
            label: 'Établissements actifs',
            value: data.active_establishments,
            icon: 'hospital',
            tone: 'teal',
          },
          {
            label: "Demandes d'inscription",
            value: data.pending_establishments,
            icon: 'clock',
            tone: 'amber',
          },
          {
            label: 'Établissements suspendus',
            value: data.suspended_establishments,
            icon: 'circle-pause',
            tone: 'neutral',
          },
          {
            label: 'Avis en ligne',
            value: data.releases_online,
            icon: 'globe',
            tone: 'sky',
          },
        ],
      },
      {
        title: 'Sur la période',
        items: [
          {
            label: 'Avis publiés',
            value: data.cases_published,
            icon: 'send',
            tone: 'teal',
          },
          {
            label: 'Consultations',
            value: views,
            detail: `${shares} ${shares > 1 ? 'partages' : 'partage'}`,
            icon: 'eye',
            tone: 'sky',
          },
          {
            label: 'Informations reçues',
            value: data.feedback_received,
            icon: 'phone',
            tone: 'coral',
          },
          {
            label: 'Dossiers clôturés',
            value: data.cases_closed,
            detail: `${data.relatives_found} avec des proches retrouvés`,
            icon: 'archive',
            tone: 'amber',
          },
        ],
      },
    ];
  });

  constructor() {
    void this.load();
  }

  protected choose(period: StatisticsPeriod): void {
    this.period.set(period);
    void this.load();
  }

  protected async load(): Promise<void> {
    const request = ++this.request;
    await this.loading.run(async () => {
      const data = await this.api.get(this.period());
      return request === this.request ? data : this.loading.value()!;
    });
  }
}
