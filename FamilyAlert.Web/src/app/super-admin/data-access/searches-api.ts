import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Page } from '../../shared/page';
import { SearchedPerson, SearchStatus } from '../../shared/searches';

export type DisableReason = 'abuse' | 'fraud' | 'duplicate' | 'requester_asked' | 'other';

export interface SearchListItem {
  id: string;
  reference: string;
  status: SearchStatus;
  attempts: number;
  next_analysis_at: string | null;
  reports: number;
  created_at: string;
}

export interface SearchReport {
  kind: 'establishment' | 'too_many_requests';
  by: string | null;
  comment: string | null;
  at: string;
  is_handled: boolean;
}

/** Ni le demandeur ni les dossiers proposés n'y figurent. */
export interface SearchDetail {
  id: string;
  reference: string;
  status: SearchStatus;
  person: SearchedPerson;
  relationship: string;
  attempts: number;
  last_analyzed_at: string | null;
  next_analysis_at: string | null;
  from_same_phone: number;
  proposals: number;
  disable_reason: DisableReason | null;
  disable_comment: string | null;
  reports: SearchReport[];
  created_at: string;
  ended_at: string | null;
}

export interface MatchingSettings {
  threshold: number;
  proposals_per_analysis: number;
  analysis_days: number[];
}

export interface SearchOverview {
  active: number;
  resolved: number;
  reported: number;
  proposals: number;
  judged: number;
  plausible: number;
  settings: MatchingSettings;
}

export const DISABLE_REASONS: Record<DisableReason, string> = {
  abuse: 'Demande abusive',
  fraud: "Soupçon d'escroquerie",
  duplicate: 'Demande en double',
  requester_asked: 'Le demandeur le souhaite',
  other: 'Autre',
};

/** Routes `/api/super-admin/searches`. */
@Injectable({ providedIn: 'root' })
export class SearchModerationApi {
  private readonly api = inject(ApiClient);
  private readonly base = '/super-admin/searches';

  search(
    q: string,
    status: SearchStatus | '',
    reported: boolean,
    offset: number,
  ): Promise<Page<SearchListItem>> {
    return this.api.get(this.base, { q, status, reported: reported ? 'true' : '', offset });
  }

  get(id: string): Promise<SearchDetail> {
    return this.api.get(`${this.base}/${id}`);
  }

  disable(id: string, reason: DisableReason, comment: string | null): Promise<SearchDetail> {
    return this.api.post(`${this.base}/${id}/disable`, { reason, comment });
  }

  clearReports(id: string): Promise<SearchDetail> {
    return this.api.post(`${this.base}/${id}/clear-reports`);
  }

  overview(): Promise<SearchOverview> {
    return this.api.get(`${this.base}/settings`);
  }

  saveSettings(settings: MatchingSettings): Promise<SearchOverview> {
    return this.api.put(`${this.base}/settings`, settings);
  }
}
