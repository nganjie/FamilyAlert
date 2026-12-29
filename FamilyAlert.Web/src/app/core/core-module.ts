import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID, NgModule } from '@angular/core';
import { authInterceptor } from './auth/auth-interceptor';

registerLocaleData(localeFr);

/** Services uniques de l'application. Importé une seule fois, par AppModule. */
@NgModule({
  providers: [
    provideHttpClient(withInterceptors([authInterceptor])),
    { provide: LOCALE_ID, useValue: 'fr' },
    // Africa/Douala : UTC+1 toute l'année.
    { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: '+0100' } },
  ],
})
export class CoreModule {}
