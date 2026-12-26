import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { AudienceTotals, StatisticsPeriod } from '../../shared/statistics';

export interface PlatformStatistics {
  from: string;
  /** Maintenant, quelle que soit la période. */
  active_establishments: number;
  pending_establishments: number;
  suspended_establishments: number;
  releases_online: number;
  /** Sur la période. */
  cases_published: number;
  cases_closed: number;
  relatives_found: number;
  feedback_received: number;
  audience: AudienceTotals;
}

/** Route `/api/super-admin/statistics`. */
@Injectable({ providedIn: 'root' })
export class PlatformStatisticsApi {
  private readonly api = inject(ApiClient);

  get(period: StatisticsPeriod): Promise<PlatformStatistics> {
    return this.api.get('/super-admin/statistics', { period });
  }
}
