import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormControl } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { Page } from '../../../shared/page';
import { Feedback } from '../../data-access/feedbacks';
import { FeedbacksApi } from '../../data-access/feedbacks-api';

/** Appels et informations reçus, tous dossiers confondus. */
@Component({
  selector: 'fa-calls-page',
  standalone: false,
  template: `
    <div class="page">
      <div class="page-header">
        <h1>Appels et informations</h1>
        @if (auth.can('record_feedback')) {
          <a class="btn" routerLink="nouveau"><svg faIcon="plus"></svg>Nouvel appel</a>
        }
      </div>
      <fieldset aria-label="Afficher">
        <div class="chips">
          <label>
            <input type="radio" [formControl]="pending" [value]="true" (change)="load(0)" />
            À traiter
          </label>
          <label>
            <input type="radio" [formControl]="pending" [value]="false" (change)="load(0)" />
            Tous
          </label>
        </div>
      </fieldset>
      <fa-page-state [task]="loading" (retry)="load()" />
      @if (loading.value(); as page) {
        <div class="card">
          @if (page.data.length > 0) {
            <fa-feedback-list [feedbacks]="page.data" (changed)="load()" />
          } @else {
            <p class="empty">
              <svg faIcon="circle-check"></svg
              >{{ pending.value ? 'Aucune information à traiter.' : 'Aucune information reçue.' }}
            </p>
          }
        </div>
        <fa-pager [meta]="page.meta" (moved)="load($event)" />
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CallsPage {
  private readonly api = inject(FeedbacksApi);
  private offset = 0;

  protected readonly auth = inject(AuthService);
  protected readonly loading = new Task<Page<Feedback>>();
  protected readonly pending = new FormControl(true, { nonNullable: true });

  constructor() {
    void this.load();
  }

  protected load(offset = this.offset): Promise<boolean> {
    this.offset = offset;
    return this.loading.run(async () => {
      const page = await this.api.search(this.pending.value, offset);
      if (page.data.length > 0 || offset === 0) {
        return page;
      }

      // La dernière information de cette page vient d'être traitée.
      this.offset = 0;
      return this.api.search(this.pending.value, 0);
    });
  }
}
