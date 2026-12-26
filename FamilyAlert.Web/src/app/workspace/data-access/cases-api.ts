import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Page } from '../../shared/page';
import { ClosureReason } from './case-types';
import {
  CaseCriteria,
  CaseDetail,
  CaseListItem,
  CaseSheetType,
  CorrectionReason,
  SaveCaseRequest,
  ToDo,
  WithdrawalReason,
} from './cases';

/** Routes `/api/cases`. */
@Injectable({ providedIn: 'root' })
export class CasesApi {
  private readonly api = inject(ApiClient);

  search(criteria: CaseCriteria): Promise<Page<CaseListItem>> {
    return this.api.get('/cases', { ...criteria });
  }

  toDo(): Promise<ToDo> {
    return this.api.get('/cases/to-do');
  }

  types(): Promise<CaseSheetType[]> {
    return this.api.get('/cases/types');
  }

  get(id: string): Promise<CaseDetail> {
    return this.api.get(`/cases/${id}`);
  }

  create(request: SaveCaseRequest): Promise<CaseDetail> {
    return this.api.post('/cases', request);
  }

  save(id: string, request: SaveCaseRequest): Promise<CaseDetail> {
    return this.api.put(`/cases/${id}`, request);
  }

  submit(id: string, version: number): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/submit`, { version });
  }

  recall(id: string): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/recall`);
  }

  approve(id: string, number: number): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/releases/${number}/approve`);
  }

  returnForCorrection(
    id: string,
    number: number,
    reason: CorrectionReason,
    comment: string | null,
  ): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/releases/${number}/return`, { reason, comment });
  }

  publish(id: string, number: number, sendToMedia: boolean): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/releases/${number}/publish`, {
      send_to_media: sendToMedia,
    });
  }

  withdraw(
    id: string,
    number: number,
    reason: WithdrawalReason,
    comment: string | null,
  ): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/releases/${number}/withdraw`, { reason, comment });
  }

  close(id: string, reason: ClosureReason, comment: string | null): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/close`, { reason, comment });
  }

  reopen(id: string): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/reopen`);
  }

  suspend(id: string, comment: string): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/suspend`, { comment });
  }

  /** L'avis en ligne reste d'actualité. */
  confirmCurrent(id: string): Promise<void> {
    return this.api.post(`/cases/${id}/still-current`);
  }

  resume(id: string): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/resume`);
  }
}
