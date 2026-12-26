import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import {
  CaseDictionaryDto,
  CaseTypeChanges,
  CaseTypeListDto,
  PreviewRequest,
  ReleasePreviewDto,
} from './case-types';

/** Routes `/api/admin/case-types`, réservées à qui administre l'établissement. */
@Injectable({ providedIn: 'root' })
export class CaseTypesApi {
  private readonly api = inject(ApiClient);

  list(): Promise<CaseTypeListDto> {
    return this.api.get('/admin/case-types');
  }

  dictionary(): Promise<CaseDictionaryDto> {
    return this.api.get('/admin/case-types/dictionary');
  }

  update(id: string, changes: CaseTypeChanges): Promise<void> {
    return this.api.put(`/admin/case-types/${id}`, changes);
  }

  preview(request: PreviewRequest): Promise<ReleasePreviewDto> {
    return this.api.post('/admin/case-types/preview', request);
  }

  addMissing(): Promise<void> {
    return this.api.post('/admin/case-types/catalog');
  }
}
