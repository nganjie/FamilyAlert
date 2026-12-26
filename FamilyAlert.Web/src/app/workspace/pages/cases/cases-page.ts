import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { Page } from '../../../shared/page';
import { CaseCriteria, CaseListItem } from '../../data-access/cases';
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
  /** Une seule rangée : l'état de l'avis, ou celui du dossier. */
  protected readonly choices: ({ label: string } & Pick<CaseCriteria, 'status' | 'stage'>)[] = [
    { label: 'Tous' },
    { status: 'draft', label: 'Brouillons' },
    { status: 'pending_approval', label: 'En attente' },
    { status: 'needs_correction', label: 'À corriger' },
    { status: 'approved', label: 'À publier' },
    { status: 'published', label: 'En ligne' },
    { stage: 'suspended', label: 'Suspendus' },
    { stage: 'closed', label: 'Clôturés' },
  ];
  protected readonly loading = new Task<Page<CaseListItem>>();
  protected readonly filter = inject(NonNullableFormBuilder).group({
    q: [''],
    choice: 0,
  });

  constructor() {
    void this.load();
  }

  protected load(offset = this.offset): Promise<boolean> {
    this.offset = offset;
    const { q, choice } = this.filter.getRawValue();
    const { status, stage } = this.choices[choice];
    return this.loading.run(() => this.api.search({ q, status, stage, offset }));
  }
}
