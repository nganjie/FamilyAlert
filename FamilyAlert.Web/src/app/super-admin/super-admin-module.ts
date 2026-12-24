import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { SuperAdminHomePage } from './pages/home/home-page';
import { SuperAdminRoutingModule } from './super-admin-routing-module';

@NgModule({
  declarations: [SuperAdminHomePage],
  imports: [SharedModule, SuperAdminRoutingModule],
})
export class SuperAdminModule {}
