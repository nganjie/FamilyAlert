import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { EstablishmentRequestPage } from './pages/establishment-request/establishment-request-page';
import { FeedbackPage } from './pages/feedback/feedback-page';
import { PortalPage } from './pages/portal/portal-page';
import { ReleasePage } from './pages/release/release-page';
import { PublicShell } from './shell/public-shell';
import { PublicRoutingModule } from './public-routing-module';

@NgModule({
  declarations: [EstablishmentRequestPage, FeedbackPage, PortalPage, PublicShell, ReleasePage],
  imports: [SharedModule, PublicRoutingModule],
})
export class PublicModule {}
