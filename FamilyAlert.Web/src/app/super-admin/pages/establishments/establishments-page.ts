import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { EstablishmentStatus, optionsOf, REGIONS } from '../../../shared/establishment-labels';
import { Page } from '../../../shared/page';
import { EstablishmentsApi } from '../../data-access/establishments-api';
import { EstablishmentListItemDto, STATUS_LABELS } from '../../data-access/models';

@Component({
  selector: 'fa-establishments-page',
  standalone: false,
  template: `
    <main class="wide">
      <h1>Établissements</h1>
      <form class="filters" role="search" [formGroup]="filter" (ngSubmit)="load(0)">
        <div class="field">
          <label for="q">Nom ou ville</label>
          <input id="q" type="search" formControlName="q" />
        </div>
        <div class="field">
          <label for="status">Afficher</label>
          <select id="status" formControlName="status" (change)="load(0)">
            <option value="">Tous</option>
            @for (status of statuses; track status.value) {
              <option [value]="status.value">{{ status.label }}</option>
            }
          </select>
        </div>
        <button type="submit" class="quiet">Rechercher</button>
      </form>
      @if (loading.error(); as message) {
        <div class="notice" role="alert">
          <p>{{ message }}</p>
          <button type="button" (click)="load()">Réessayer</button>
        </div>
      }
      @if (loading.value(); as page) {
        <ul class="list">
          @for (item of page.data; track item.id) {
            <li>
              <h2>
                <a [routerLink]="item.id">{{ item.name }}</a>
              </h2>
              <p>
                <strong>{{ labels[item.status] }}</strong> · {{ item.city }},
                {{ regions[item.region] }} · demande du
                {{ item.created_at | date: 'd MMMM y' }}
              </p>
            </li>
          } @empty {
            <li>Aucun établissement à afficher.</li>
          }
        </ul>
        <fa-pager [meta]="page.meta" (moved)="load($event)" />
      } @else if (loading.running()) {
        <p role="status">Chargement…</p>
      }
    </main>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentsPage {
  private readonly api = inject(EstablishmentsApi);
  private offset = 0;

  protected readonly labels = STATUS_LABELS;
  protected readonly regions = REGIONS;
  protected readonly statuses = optionsOf(STATUS_LABELS);
  protected readonly loading = new Task<Page<EstablishmentListItemDto>>();
  protected readonly filter = inject(NonNullableFormBuilder).group({
    q: [''],
    status: ['' as EstablishmentStatus | ''],
  });

  constructor() {
    void this.load();
  }

  protected load(offset = this.offset): Promise<boolean> {
    this.offset = offset;
    const { q, status } = this.filter.getRawValue();
    return this.loading.run(() => this.api.search(q, status, offset));
  }
}
