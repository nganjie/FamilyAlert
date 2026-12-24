import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { SuperAdminAccountPage } from './pages/account/account-page';
import { EstablishmentPage } from './pages/establishments/establishment-page';
import { EstablishmentsPage } from './pages/establishments/establishments-page';
import { SuperAdminShell } from './shell/super-admin-shell';
import { SuperAdminRoutingModule } from './super-admin-routing-module';

@NgModule({
  declarations: [EstablishmentPage, EstablishmentsPage, SuperAdminAccountPage, SuperAdminShell],
  imports: [SharedModule, SuperAdminRoutingModule],
})
export class SuperAdminModule {}
