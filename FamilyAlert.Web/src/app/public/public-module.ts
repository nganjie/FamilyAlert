import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { EstablishmentRequestPage } from './pages/establishment-request/establishment-request-page';
import { FeedbackPage } from './pages/feedback/feedback-page';
import { PortalPage } from './pages/portal/portal-page';
import { ReleasePage } from './pages/release/release-page';
import { MySearchPage } from './pages/search/my-search-page';
import { PersonFields } from './pages/search/person-fields';
import { SearchPage } from './pages/search/search-page';
import { PublicShell } from './shell/public-shell';
import { PublicRoutingModule } from './public-routing-module';

@NgModule({
  declarations: [
    EstablishmentRequestPage,
    FeedbackPage,
    MySearchPage,
    PersonFields,
    PortalPage,
    PublicShell,
    ReleasePage,
    SearchPage,
  ],
  imports: [SharedModule, PublicRoutingModule],
})
export class PublicModule {}
