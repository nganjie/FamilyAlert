import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { EstablishmentRequestPage } from './pages/establishment-request/establishment-request-page';
import { PublicHomePage } from './pages/home/home-page';
import { PublicRoutingModule } from './public-routing-module';

@NgModule({
  declarations: [EstablishmentRequestPage, PublicHomePage],
  imports: [SharedModule, PublicRoutingModule],
})
export class PublicModule {}
