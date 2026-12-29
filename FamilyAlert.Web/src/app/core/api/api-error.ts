import { HttpErrorResponse } from '@angular/common/http';

/** Refus de l'API, avec son code stable. `network` quand aucune réponse n'est arrivée. */
export class ApiError extends Error {
  constructor(
    readonly code: string,
    readonly status: number,
  ) {
    super(code);
  }

  static from(error: unknown): ApiError {
    if (error instanceof ApiError) {
      return error;
    }

    if (error instanceof HttpErrorResponse && error.status > 0) {
      const code = (error.error as { error_code?: unknown } | null)?.error_code;
      return new ApiError(typeof code === 'string' ? code : 'server.unexpected', error.status);
    }

    return new ApiError('network', 0);
  }
}
