import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Task } from '../../../core/api/task';
import {
  ESTABLISHMENT_TYPES,
  optionsOf,
  Region,
  REGIONS,
} from '../../../shared/establishment-labels';
import { EMAIL, PHONE, readyToSend } from '../../../shared/forms';
import { AdminApi } from '../../data-access/admin-api';
import { EstablishmentProfileDto } from '../../data-access/models';

@Component({
  selector: 'fa-establishment-settings',
  standalone: false,
  template: `
    <h2>Établissement</h2>
    @if (loading.error(); as message) {
      <div class="notice" role="alert">
        <p>{{ message }}</p>
        <button type="button" (click)="load()">Réessayer</button>
      </div>
    }
    @if (loading.value(); as profile) {
      <p>
        <strong>{{ profile.name }}</strong><br />{{ types[profile.type] }}
      </p>
      <p class="hint">
        Le nom et le type ont été vérifiés. Pour les corriger, adressez-vous à l'équipe FamilyAlert.
      </p>
      <form [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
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
          for="address"
          label="Adresse ou repère (facultatif)"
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
        @if (saving.error(); as message) {
          <p class="notice" role="alert">{{ message }}</p>
        }
        @if (isSaved()) {
          <p role="status">Informations enregistrées.</p>
        }
        <button type="submit" [disabled]="saving.running()">Enregistrer</button>
      </form>
    } @else if (loading.running()) {
      <p role="status">Chargement…</p>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentSettings {
  private readonly api = inject(AdminApi);

  protected readonly types = ESTABLISHMENT_TYPES;
  protected readonly regions = optionsOf(REGIONS);
  protected readonly loading = new Task<EstablishmentProfileDto>();
  protected readonly saving = new Task();
  protected readonly isSaved = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    region: ['littoral' as Region, Validators.required],
    city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    address: ['', Validators.maxLength(250)],
    phone: ['', PHONE],
    email: ['', EMAIL],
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
    this.isSaved.set(false);
    if (!readyToSend(this.form, event)) {
      return;
    }

    const version = this.loading.value()!.version;
    if (
      await this.saving.run(() => this.api.updateEstablishment(this.form.getRawValue(), version))
    ) {
      this.isSaved.set(true);
      await this.load();
    }
  }
}
