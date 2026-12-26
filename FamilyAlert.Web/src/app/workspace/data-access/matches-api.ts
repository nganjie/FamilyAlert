import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Page } from '../../shared/page';
import { CallerContact } from './feedbacks';
import { MatchDetail, MatchListItem } from './matches';

/** Pistes proposées à l'établissement. */
@Injectable({ providedIn: 'root' })
export class MatchesApi {
  private readonly api = inject(ApiClient);

  search(pending: boolean, offset: number): Promise<Page<MatchListItem>> {
    return this.api.get('/matches', { pending: String(pending), offset });
  }

  get(id: string): Promise<MatchDetail> {
    return this.api.get(`/matches/${id}`);
  }

  accept(id: string): Promise<MatchDetail> {
    return this.api.post(`/matches/${id}/plausible`);
  }

  confirm(id: string): Promise<MatchDetail> {
    return this.api.post(`/matches/${id}/confirm`);
  }

  dismiss(id: string, comment: string | null): Promise<MatchDetail> {
    return this.api.post(`/matches/${id}/dismiss`, { comment });
  }

  /** Chaque appel est noté dans le journal de l'établissement. */
  contact(id: string): Promise<CallerContact> {
    return this.api.post(`/matches/${id}/contact`);
  }

  report(id: string, comment: string): Promise<void> {
    return this.api.post(`/matches/${id}/report`, { comment });
  }
}
