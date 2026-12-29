import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import {
  CaseListItem,
  personName,
  STAGE_LABELS,
  STATUS_LABELS,
  STATUS_TONES,
} from '../../data-access/cases';
import { FAMILY_TONES } from '../../data-access/case-types';

/** Lignes d'une liste de dossiers. */
@Component({
  selector: 'fa-case-rows',
  standalone: false,
  template: `
    <ul class="rows">
      @for (item of cases(); track item.id) {
        <li>
          <a [routerLink]="['/espace/dossiers', item.id].concat(step() ?? [])">
            <span class="icon-tile" [attr.data-tone]="familyTones[item.family]">
              <svg faIcon="user-round"></svg>
            </span>
            <span class="text">
              <strong>{{ personName(item) }}</strong>
              <small>{{ item.type_name }}</small>
              <small>
                {{ item.reference }} · modifié le {{ item.updated_at | date: "d MMM 'à' HH:mm" }}
              </small>
            </span>
            <span class="pills">
              @if (item.is_online && item.status !== 'published') {
                <span class="pill" data-tone="teal">En ligne</span>
              }
              @if (item.pending_feedbacks > 0) {
                <span class="pill" data-tone="coral">
                  {{ item.pending_feedbacks }}
                  {{ item.pending_feedbacks > 1 ? 'appels' : 'appel' }} à traiter
                </span>
              }
              @if (item.stage === 'active') {
                <span class="pill" [attr.data-tone]="tones[item.status]">
                  {{ labels[item.status] }}
                </span>
              } @else {
                <span class="pill" data-tone="neutral">{{ stages[item.stage] }}</span>
              }
            </span>
            <svg faIcon="chevron-right"></svg>
          </a>
        </li>
      }
    </ul>
  `,
  styleUrl: './case-rows.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseRows {
  readonly cases = input.required<CaseListItem[]>();
  /** Page du dossier à ouvrir directement. */
  readonly step = input<'valider' | 'modifier'>();

  protected readonly personName = personName;
  protected readonly labels = STATUS_LABELS;
  protected readonly stages = STAGE_LABELS;
  protected readonly tones = STATUS_TONES;
  protected readonly familyTones = FAMILY_TONES;
}
