import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { ActivationDto } from '../../shared/components/activation-link';
import { EstablishmentStatus, EstablishmentType } from '../../shared/establishment-labels';
import { Page } from '../../shared/page';
import {
  CreatedEstablishmentDto,
  EstablishmentDetailDto,
  EstablishmentListItemDto,
} from './models';

/** Routes `/api/super-admin/establishments`. */
@Injectable({ providedIn: 'root' })
export class EstablishmentsApi {
  private readonly api = inject(ApiClient);
  private readonly base = '/super-admin/establishments';

  search(
    q: string,
    status: EstablishmentStatus | '',
    offset: number,
  ): Promise<Page<EstablishmentListItemDto>> {
    return this.api.get(this.base, { q, status, offset });
  }

  get(id: string): Promise<EstablishmentDetailDto> {
    return this.api.get(`${this.base}/${id}`);
  }

  create(establishment: Record<string, string>): Promise<CreatedEstablishmentDto> {
    return this.api.post(this.base, establishment);
  }

  approve(id: string): Promise<ActivationDto> {
    return this.api.post(`${this.base}/${id}/approve`);
  }

  reject(id: string, reason: string): Promise<{ email_sent: boolean }> {
    return this.api.post(`${this.base}/${id}/reject`, { reason });
  }

  suspend(id: string, reason: string): Promise<void> {
    return this.api.post(`${this.base}/${id}/suspend`, { reason });
  }

  reactivate(id: string): Promise<void> {
    return this.api.post(`${this.base}/${id}/reactivate`);
  }

  updateIdentity(
    id: string,
    name: string,
    type: EstablishmentType,
    version: number,
  ): Promise<void> {
    return this.api.put(`${this.base}/${id}`, { name, type, version });
  }
}
