import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';
import { ApiResponse } from './api-response';

export type QueryValues = Record<string, string | number | null | undefined>;
type Headers = Record<string, string>;

/** Appels à l'API : renvoie la donnée, ou lève une `ApiError`. */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  get<T>(path: string, query: QueryValues = {}, headers: Headers = {}): Promise<T> {
    let params = new HttpParams();
    for (const [name, value] of Object.entries(query)) {
      if (value !== null && value !== undefined && value !== '') {
        params = params.set(name, value);
      }
    }

    return this.read(
      this.http.get<ApiResponse<T>>(environment.apiBaseUrl + path, { params, headers }),
    );
  }

  post<T = void>(path: string, body: unknown = null, headers: Headers = {}): Promise<T> {
    return this.read(
      this.http.post<ApiResponse<T>>(environment.apiBaseUrl + path, body, { headers }),
    );
  }

  put<T = void>(path: string, body: unknown, headers: Headers = {}): Promise<T> {
    return this.read(
      this.http.put<ApiResponse<T>>(environment.apiBaseUrl + path, body, { headers }),
    );
  }

  delete(path: string): Promise<void> {
    return this.read(this.http.delete<ApiResponse<void>>(environment.apiBaseUrl + path));
  }

  /** Fichier produit par l'API. Un refus arrive en JSON, comme partout. */
  async download(path: string): Promise<Blob> {
    try {
      return await firstValueFrom(
        this.http.get(environment.apiBaseUrl + path, { responseType: 'blob' }),
      );
    } catch (error) {
      throw ApiError.from(await withReadableBody(error));
    }
  }

  private async read<T>(request: Observable<ApiResponse<T>>): Promise<T> {
    try {
      return (await firstValueFrom(request)).data as T;
    } catch (error) {
      throw ApiError.from(error);
    }
  }
}

/** Pour un fichier, le navigateur livre aussi l'erreur sous forme de fichier. */
async function withReadableBody(error: unknown): Promise<unknown> {
  if (!(error instanceof HttpErrorResponse) || !(error.error instanceof Blob)) {
    return error;
  }

  const { headers, status, statusText, url } = error;
  const body: unknown = await error.error
    .text()
    .then((text) => JSON.parse(text) as unknown)
    .catch(() => null);
  return new HttpErrorResponse({
    error: body,
    headers,
    status,
    statusText,
    url: url ?? undefined,
  });
}
