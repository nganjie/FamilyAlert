import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Task } from '../../../core/api/task';
import {
  ESTABLISHMENT_TYPES,
  optionsOf,
  Region,
  REGIONS,
} from '../../../shared/establishment-labels';
import { EMAIL, PHONE, readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import { AdminApi } from '../../data-access/admin-api';
import { EstablishmentProfileDto } from '../../data-access/models';

@Component({
  selector: 'fa-establishment-settings',
  standalone: false,
  template: `
    <section class="card">
      <h2>Établissement</h2>
      <fa-page-state [task]="loading" (retry)="load()" />
      @if (loading.value(); as profile) {
        <div class="inset">
          <p>
            <strong>{{ profile.name }}</strong><br />{{ types[profile.type] }}
          </p>
          <p class="hint">
            Le nom et le type ont été vérifiés. Pour les corriger, adressez-vous à l'équipe
            FamilyAlert.
          </p>
        </div>
        <form class="stack" [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
          <div class="fields is-double">
            <fa-field for="region" label="Région" [control]="form.controls.region">
              <select id="region" formControlName="region">
                @for (region of regions; track region.value) {
                  <option [value]="region.value">{{ region.label }}</option>
                }
              </select>
            </fa-field>
            <fa-field for="city" label="Ville" [control]="form.controls.city">
              <input id="city" formControlName="city" />
            </fa-field>
            <fa-field
              class="is-wide"
              for="address"
              label="Adresse ou repère"
              isOptional
              [control]="form.controls.address"
            >
              <input id="address" formControlName="address" />
            </fa-field>
            <fa-field for="phone" label="Téléphone officiel" [control]="form.controls.phone">
              <input id="phone" type="tel" formControlName="phone" />
            </fa-field>
            <fa-field for="email" label="E-mail officiel" [control]="form.controls.email">
              <input id="email" type="email" formControlName="email" />
            </fa-field>
          </div>
          <fa-field
            for="quiet-days"
            label="Avis sans nouvelle"
            hint="Nombre de jours sans appel ni action avant de vous le signaler, de 2 à 90."
            [control]="form.controls.quiet_days"
          >
            <input
              id="quiet-days"
              class="days"
              type="number"
              inputmode="numeric"
              min="2"
              max="90"
              formControlName="quiet_days"
            />
          </fa-field>
          <label class="choice">
            <input
              type="checkbox"
              role="switch"
              class="switch"
              formControlName="allows_self_approval"
            />
            <span>
              Valider ses propres avis
              <small>
                À activer seulement si une seule personne peut valider. Le dossier l'indiquera.
              </small>
            </span>
          </label>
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
    </section>
  `,
  styles: '.days { max-width: 8rem; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentSettings {
  private readonly api = inject(AdminApi);
  private readonly toast = inject(ToastService);

  protected readonly types = ESTABLISHMENT_TYPES;
  protected readonly regions = optionsOf(REGIONS);
  protected readonly loading = new Task<EstablishmentProfileDto>();
  protected readonly saving = new Task();
  protected readonly form = inject(NonNullableFormBuilder).group({
    region: ['littoral' as Region, Validators.required],
    city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    address: ['', Validators.maxLength(250)],
    phone: ['', PHONE],
    email: ['', EMAIL],
    allows_self_approval: [false],
    quiet_days: [7, [Validators.required, Validators.min(2), Validators.max(90)]],
  });

  constructor() {
    void this.load();
  }

  protected async load(): Promise<void> {
    if (await this.loading.run(() => this.api.establishment())) {
      const profile = this.loading.value()!;
      this.form.reset({ ...profile, address: profile.address ?? '' });
    }
  }

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const version = this.loading.value()!.version;
    if (
      await this.saving.run(() => this.api.updateEstablishment(this.form.getRawValue(), version))
    ) {
      this.toast.show('Informations enregistrées.');
      await this.load();
    }
  }
}
