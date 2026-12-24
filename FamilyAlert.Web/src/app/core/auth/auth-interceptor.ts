import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth-service';

/** Routes appelées sans être connecté : leur 401 parle du mot de passe, pas de la session. */
const ANONYMOUS =
  /\/(health|public\/.*|auth\/(login|verify-device|activate|forgot-password|reset-password))$/;

/** Ajoute le jeton aux appels vers l'API ; un 401 ferme la session. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(`${environment.apiBaseUrl}/`) || ANONYMOUS.test(request.url)) {
    return next(request);
  }

  const auth = inject(AuthService);
  const token = auth.token();
  const authorized =
    token === null ? request : request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  return next(authorized).pipe(
    catchError((error: unknown) => {
      // Une réponse tardive à un ancien jeton ne ferme pas la session ouverte depuis.
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        auth.isSignedIn() &&
        auth.token() === token
      ) {
        auth.expire();
      }

      return throwError(() => error);
    }),
  );
};
