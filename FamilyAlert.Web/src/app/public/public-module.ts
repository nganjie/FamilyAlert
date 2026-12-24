import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { PublicHomePage } from './pages/home/home-page';
import { PublicRoutingModule } from './public-routing-module';

@NgModule({
  declarations: [PublicHomePage],
  imports: [SharedModule, PublicRoutingModule],
})
export class PublicModule {}
