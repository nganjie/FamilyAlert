import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { EstablishmentRequestPage } from './pages/establishment-request/establishment-request-page';
import { PublicHomePage } from './pages/home/home-page';
import { PublicShell } from './shell/public-shell';
import { PublicRoutingModule } from './public-routing-module';

@NgModule({
  declarations: [EstablishmentRequestPage, PublicHomePage, PublicShell],
  imports: [SharedModule, PublicRoutingModule],
})
export class PublicModule {}
