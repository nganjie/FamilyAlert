import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Page } from '../../shared/page';
import { CallerContact, Feedback, HandleFeedbackRequest, RecordFeedbackRequest } from './feedbacks';

/** Informations reçues par l'établissement. */
@Injectable({ providedIn: 'root' })
export class FeedbacksApi {
  private readonly api = inject(ApiClient);

  search(pending: boolean, offset: number): Promise<Page<Feedback>> {
    return this.api.get('/feedbacks', { pending: String(pending), offset });
  }

  list(caseId: string): Promise<Feedback[]> {
    return this.api.get(`/cases/${caseId}/feedbacks`);
  }

  record(caseId: string, request: RecordFeedbackRequest): Promise<Feedback> {
    return this.api.post(`/cases/${caseId}/feedbacks`, request);
  }

  handle(id: string, request: HandleFeedbackRequest): Promise<Feedback> {
    return this.api.put(`/feedbacks/${id}`, request);
  }

  /** Chaque appel est noté dans le journal de l'établissement. */
  contact(id: string): Promise<CallerContact> {
    return this.api.post(`/feedbacks/${id}/contact`);
  }
}
