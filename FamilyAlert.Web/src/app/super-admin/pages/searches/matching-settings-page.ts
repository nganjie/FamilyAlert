import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Task } from '../../../core/api/task';
import { readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import { SearchModerationApi, SearchOverview } from '../../data-access/searches-api';

function readDays(text: string): number[] {
  return text
    .split(/[\s,;]+/)
    .filter(Boolean)
    .map(Number);
}

/** Même règle que le serveur : 0 d'abord, puis des jours croissants, douze au plus. */
function daysValidator(control: AbstractControl<string>): ValidationErrors | null {
  const days = readDays(control.value);
  const isValid =
    days.length > 0 &&
    days.length <= 12 &&
    days[0] === 0 &&
    days.every((d, i) => Number.isInteger(d) && d <= 365 && (i === 0 || d > days[i - 1]));
  return isValid ? null : { days: true };
}

/** Réglages du moteur, à ajuster d'après les pistes jugées plausibles. */
@Component({
  selector: 'fa-matching-settings-page',
  standalone: false,
  template: `
    <div class="page narrow">
      <a class="with-icon" routerLink="/superadmin/recherches">
        <svg faIcon="arrow-left"></svg>Toutes les demandes
      </a>
      <h1>Réglages des comparaisons</h1>
      <fa-page-state [task]="loading" (retry)="load()" />
      @if (loading.value(); as data) {
        <form class="card" [formGroup]="form" (ngSubmit)="save($event)" novalidate>
          @if (data.judged > 0) {
            <p>
              {{ data.plausible }}
              {{ data.plausible > 1 ? 'pistes plausibles' : 'piste plausible' }} sur
              {{ data.judged }} examinées.
            </p>
          }
          <div class="fields">
            <fa-field
              for="threshold"
              label="Ressemblance minimale, sur 100"
              hint="De 40 à 95. Plus haut : moins de pistes, mais plus sûres."
              [control]="form.controls.threshold"
            >
              <input id="threshold" type="number" inputmode="numeric" formControlName="threshold" />
            </fa-field>
            <fa-field
              for="proposals"
              label="Pistes au plus par comparaison"
              hint="De 1 à 10."
              [control]="form.controls.proposals"
            >
              <input id="proposals" type="number" inputmode="numeric" formControlName="proposals" />
            </fa-field>
            <fa-field
              for="days"
              label="Jours de comparaison après la demande"
              hint="Séparés par des virgules, en commençant par 0. Douze au plus, jusqu'à 365."
              [control]="form.controls.days"
            >
              <input id="days" formControlName="days" autocomplete="off" />
            </fa-field>
          </div>
          @if (saving.error(); as message) {
            <fa-error [text]="message" />
          }
          <div class="actions">
            <button
              type="submit"
              class="btn"
              [disabled]="saving.running()"
              [attr.aria-busy]="saving.running()"
            >
              Enregistrer
            </button>
          </div>
        </form>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MatchingSettingsPage {
  private readonly api = inject(SearchModerationApi);
  private readonly toast = inject(ToastService);

  protected readonly loading = new Task<SearchOverview>();
  protected readonly saving = new Task();
  protected readonly form = inject(NonNullableFormBuilder).group({
    threshold: [60, [Validators.required, Validators.min(40), Validators.max(95)]],
    proposals: [3, [Validators.required, Validators.min(1), Validators.max(10)]],
    days: ['', daysValidator],
  });

  constructor() {
    void this.load();
  }

  protected async load(): Promise<void> {
    if (await this.loading.run(() => this.api.overview())) {
      const { settings } = this.loading.value()!;
      this.form.reset({
        threshold: settings.threshold,
        proposals: settings.proposals_per_analysis,
        days: settings.analysis_days.join(', '),
      });
    }
  }

  protected async save(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const { threshold, proposals, days } = this.form.getRawValue();
    const isDone = await this.saving.run(async () => {
      await this.api.saveSettings({
        threshold,
        proposals_per_analysis: proposals,
        analysis_days: readDays(days),
      });
    });
    if (isDone) {
      this.toast.show('Réglages enregistrés.');
    }
  }
}
