import { provideHttpClient } from '@angular/common/http';
import { NgModule } from '@angular/core';

/** Services uniques de l'application. Importé une seule fois, par AppModule. */
@NgModule({
  providers: [provideHttpClient()],
})
export class CoreModule {}
