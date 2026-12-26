import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { personName } from '../../data-access/cases';
import { MATCH_STATUS_LABELS, MATCH_STATUS_TONES, MatchListItem } from '../../data-access/matches';

/** Lignes de pistes : le score, le dossier concerné et l'état. */
@Component({
  selector: 'fa-match-rows',
  standalone: false,
  template: `
    <ul class="rows">
      @for (item of matches(); track item.id) {
        <li>
          <a [routerLink]="['/espace/pistes', item.id]">
            <span class="score" [attr.data-tone]="tones[item.status]">
              <span class="sr-only">Ressemblance</span>{{ item.score }}
            </span>
            <span class="text">
              <strong>{{ personName(item.case) }}</strong>
              <small>
                {{ item.case.reference }} · demande {{ item.search_reference }} ·
                {{ item.created_at | date: 'd MMM' }}
              </small>
            </span>
            <span class="pill" [attr.data-tone]="tones[item.status]">{{
              labels[item.status]
            }}</span>
            <svg faIcon="chevron-right"></svg>
          </a>
        </li>
      }
    </ul>
  `,
  styleUrl: './match-rows.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MatchRows {
  readonly matches = input.required<MatchListItem[]>();

  protected readonly personName = personName;
  protected readonly labels = MATCH_STATUS_LABELS;
  protected readonly tones = MATCH_STATUS_TONES;
}
