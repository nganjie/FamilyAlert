import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormControl } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { Page } from '../../../shared/page';
import { MatchListItem } from '../../data-access/matches';
import { MatchesApi } from '../../data-access/matches-api';

/** Demandes de recherche qui ressemblent à un dossier de l'établissement. */
@Component({
  selector: 'fa-matches-page',
  standalone: false,
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Pistes</h1>
          <p>Des demandes de recherche qui ressemblent à vos dossiers.</p>
        </div>
      </div>
      <fieldset aria-label="Afficher">
        <div class="chips">
          <label>
            <input type="radio" [formControl]="pending" [value]="true" (change)="load(0)" />
            À examiner
          </label>
          <label>
            <input type="radio" [formControl]="pending" [value]="false" (change)="load(0)" />
            Toutes
          </label>
        </div>
      </fieldset>
      <fa-page-state [task]="loading" (retry)="load()" />
      @if (loading.value(); as page) {
        <div class="card">
          @if (page.data.length > 0) {
            <fa-match-rows [matches]="page.data" />
          } @else {
            <p class="empty">
              <svg faIcon="circle-check"></svg
              >{{ pending.value ? 'Aucune piste à examiner.' : 'Aucune piste reçue.' }}
            </p>
          }
        </div>
        <fa-pager [meta]="page.meta" (moved)="load($event)" />
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MatchesPage {
  private readonly api = inject(MatchesApi);
  private offset = 0;

  protected readonly loading = new Task<Page<MatchListItem>>();
  protected readonly pending = new FormControl(true, { nonNullable: true });

  constructor() {
    void this.load();
  }

  protected load(offset = this.offset): Promise<boolean> {
    this.offset = offset;
    return this.loading.run(() => this.api.search(this.pending.value, offset));
  }
}
