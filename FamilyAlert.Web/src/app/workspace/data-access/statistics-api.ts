import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { AudienceTotals, StatisticsPeriod } from '../../shared/statistics';
import { ClosureReason } from './case-types';

/** Résultats de l'établissement. Une durée est la médiane, en heures ; vide sans donnée. */
export interface Statistics {
  from: string;
  cases_opened: number;
  cases_published: number;
  publication_hours: number | null;
  decisions: number;
  decision_hours: number | null;
  returns: number;
  /** Dossiers en ligne au moins un moment dans la période. */
  cases_online: number;
  feedback_received: number;
  feedback_from_form: number;
  media_sent: number;
  media_failed: number;
  audience: AudienceTotals;
  trend: { start: string; views: number }[];
  closures: { reason: ClosureReason; count: number }[];
  top_releases: { case_id: string; reference: string; views: number; shares: number }[];
}

/** Route `/api/statistics`. */
@Injectable({ providedIn: 'root' })
export class StatisticsApi {
  private readonly api = inject(ApiClient);

  get(period: StatisticsPeriod): Promise<Statistics> {
    return this.api.get('/statistics', { period });
  }
}
