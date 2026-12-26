import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Page } from '../../shared/page';
import {
  CaseDetail,
  CaseListItem,
  CaseSheetType,
  CorrectionReason,
  ReleaseStatus,
  SaveCaseRequest,
  ToDo,
  WithdrawalReason,
} from './cases';

/** Routes `/api/cases`. */
@Injectable({ providedIn: 'root' })
export class CasesApi {
  private readonly api = inject(ApiClient);

  search(
    q: string,
    status: ReleaseStatus | '',
    offset: number,
    limit?: number,
  ): Promise<Page<CaseListItem>> {
    return this.api.get('/cases', { q, status, offset, limit });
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

  publish(id: string, number: number): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/releases/${number}/publish`);
  }

  withdraw(
    id: string,
    number: number,
    reason: WithdrawalReason,
    comment: string | null,
  ): Promise<CaseDetail> {
    return this.api.post(`/cases/${id}/releases/${number}/withdraw`, { reason, comment });
  }
}
