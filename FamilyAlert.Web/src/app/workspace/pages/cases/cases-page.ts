import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { Page } from '../../../shared/page';
import { CaseListItem, ReleaseStatus } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';

@Component({
  selector: 'fa-cases-page',
  standalone: false,
  templateUrl: './cases-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CasesPage {
  private readonly api = inject(CasesApi);
  private offset = 0;

  protected readonly auth = inject(AuthService);
  protected readonly choices: { value: ReleaseStatus | ''; label: string }[] = [
    { value: '', label: 'Tous' },
    { value: 'draft', label: 'Brouillons' },
    { value: 'pending_approval', label: 'En attente' },
    { value: 'needs_correction', label: 'À corriger' },
    { value: 'approved', label: 'À publier' },
    { value: 'published', label: 'En ligne' },
  ];
  protected readonly loading = new Task<Page<CaseListItem>>();
  protected readonly filter = inject(NonNullableFormBuilder).group({
    q: [''],
    status: ['' as ReleaseStatus | ''],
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
