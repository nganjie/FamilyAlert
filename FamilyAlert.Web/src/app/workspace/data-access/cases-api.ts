import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Page } from '../../shared/page';
import { CaseDetail, CaseListItem, CaseSheetType, ReleaseStatus, SaveCaseRequest } from './cases';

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
}
