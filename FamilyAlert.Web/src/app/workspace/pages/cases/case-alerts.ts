import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';
import { CaseDetail, CORRECTION_REASONS } from '../../data-access/cases';

/** Ce qu'il faut savoir avant de reprendre la fiche : motif d'un retour, ou absence de validateur. */
@Component({
  selector: 'fa-case-alerts',
  standalone: false,
  template: `
    @if (correction(); as decision) {
      <div class="message" data-tone="coral">
        <svg faIcon="pencil"></svg>
        <div>
          <p>
            <strong>À corriger : {{ reasons[decision.reason!] }}</strong>
          </p>
          @if (decision.comment) {
            <p class="comment">{{ decision.comment }}</p>
          }
          <small>
            {{ decision.decided_by }} · {{ decision.decided_at | date: "d MMMM 'à' HH:mm" }}
          </small>
        </div>
      </div>
    }
    @if (hasNoApprover()) {
      <div class="message" data-tone="amber">
        <svg faIcon="triangle-alert"></svg>
        <div>
          <p>
            Personne ne peut valider cet avis. Un administrateur doit donner le rôle Validation à
            une autre personne, ou autoriser chacun à valider ses propres avis.
          </p>
          @if (auth.can('administer')) {
            <a class="with-icon" routerLink="/espace/reglages/utilisateurs">Choisir une personne</a>
            <a class="with-icon" routerLink="/espace/reglages/etablissement">
              Autoriser dans les réglages
            </a>
          }
        </div>
      </div>
    }
  `,
  styleUrl: './case-alerts.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseAlerts {
  protected readonly auth = inject(AuthService);

  readonly detail = input.required<CaseDetail>();

  protected readonly reasons = CORRECTION_REASONS;
  protected readonly correction = computed(() => {
    const { status, versions } = this.detail();
    return status === 'needs_correction' ? versions[0].decision : null;
  });
  protected readonly hasNoApprover = computed(() => {
    const { status, has_approver } = this.detail();
    return !has_approver && status !== 'approved' && this.auth.can('submit_releases');
  });
}
