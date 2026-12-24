import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../../core/api/api-response';
import { HealthDto } from './models';

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  /** Une base injoignable répond 503 : l'appel est alors en erreur. */
  check(): Observable<ApiResponse<HealthDto>> {
    return this.http.get<ApiResponse<HealthDto>>(`${environment.apiBaseUrl}/health`);
  }
}
