import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { ApiResponse } from './api-response';

export type QueryValues = Record<string, string | number | null | undefined>;

/** Appels à l'API : renvoie la donnée, ou lève une `ApiError`. */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  get<T>(path: string, query: QueryValues = {}): Promise<T> {
    let params = new HttpParams();
    for (const [name, value] of Object.entries(query)) {
      if (value !== null && value !== undefined && value !== '') {
        params = params.set(name, value);
      }
    }

    return this.read(this.http.get<ApiResponse<T>>(environment.apiBaseUrl + path, { params }));
  }

  post<T = void>(path: string, body: unknown = null): Promise<T> {
    return this.read(this.http.post<ApiResponse<T>>(environment.apiBaseUrl + path, body));
  }

  put<T = void>(path: string, body: unknown): Promise<T> {
    return this.read(this.http.put<ApiResponse<T>>(environment.apiBaseUrl + path, body));
  }

  private async read<T>(request: Observable<ApiResponse<T>>): Promise<T> {
    try {
      return (await firstValueFrom(request)).data as T;
    } catch (error) {
      throw ApiError.from(error);
    }
  }
}
