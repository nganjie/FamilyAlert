import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { EstablishmentStatus, optionsOf, REGIONS } from '../../../shared/establishment-labels';
import { Page } from '../../../shared/page';
import { EstablishmentsApi } from '../../data-access/establishments-api';
import { EstablishmentListItemDto, STATUS_LABELS, STATUS_TONES } from '../../data-access/models';

@Component({
  selector: 'fa-establishments-page',
  standalone: false,
  templateUrl: './establishments-page.html',
  styleUrl: './establishments-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentsPage {
  private readonly api = inject(EstablishmentsApi);
  private offset = 0;

  protected readonly labels = STATUS_LABELS;
  protected readonly regions = REGIONS;
  protected readonly tones = STATUS_TONES;
  protected readonly choices = [{ value: '', label: 'Tous' }, ...optionsOf(STATUS_LABELS)];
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
