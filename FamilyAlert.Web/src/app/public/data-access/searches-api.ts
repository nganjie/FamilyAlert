import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { SearchedPerson, SearchStatus } from '../../shared/searches';

export interface SubmitSearch {
  person: SearchedPerson;
  relationship: string;
  name: string;
  phone: string;
  consent: boolean;
  /** Champ piège. */
  website: string;
}

export interface SearchSession {
  session: string;
  tracking_code: string;
  reference: string;
}

/** Demande vue par la personne qui l'a faite. */
export interface MySearch {
  reference: string;
  status: SearchStatus;
  next_analysis_at: string | null;
  can_reactivate: boolean;
  person: SearchedPerson;
  created_at: string;
  version: number;
}

export type SearchAction = 'resolve' | 'withdraw' | 'reactivate';

/** Routes `/api/public/searches` : dépôt et suivi d'une demande, sans compte. */
@Injectable({ providedIn: 'root' })
export class SearchesApi {
  private readonly api = inject(ApiClient);
  private readonly base = '/public/searches';

  async isOpen(): Promise<boolean> {
    return (await this.api.get<{ is_open: boolean }>(`${this.base}/availability`)).is_open;
  }

  submit(body: SubmitSearch): Promise<{ id: string }> {
    return this.api.post(this.base, body);
  }

  resendCode(id: string): Promise<void> {
    return this.api.post(`${this.base}/${id}/code`);
  }

  confirm(id: string, code: string): Promise<SearchSession> {
    return this.api.post(`${this.base}/${id}/confirm`, { code });
  }

  sendTrackingCode(trackingCode: string): Promise<void> {
    return this.api.post(`${this.base}/track/${encodeURIComponent(trackingCode)}/code`);
  }

  openSession(trackingCode: string, code: string): Promise<SearchSession> {
    return this.api.post(`${this.base}/track/${encodeURIComponent(trackingCode)}/session`, {
      code,
    });
  }

  mine(session: string): Promise<MySearch> {
    return this.api.get(`${this.base}/mine`, {}, headers(session));
  }

  update(session: string, person: SearchedPerson, version: number): Promise<MySearch> {
    return this.api.put(`${this.base}/mine`, { person, version }, headers(session));
  }

  act(session: string, action: SearchAction): Promise<MySearch> {
    return this.api.post(`${this.base}/mine/${action}`, null, headers(session));
  }
}

const headers = (session: string) => ({ 'X-Search-Session': session });
