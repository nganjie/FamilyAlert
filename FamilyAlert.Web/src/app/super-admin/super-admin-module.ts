import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { SuperAdminAccountPage } from './pages/account/account-page';
import { EstablishmentPage } from './pages/establishments/establishment-page';
import { EstablishmentsPage } from './pages/establishments/establishments-page';
import { NewEstablishmentPage } from './pages/establishments/new-establishment-page';
import { MatchingSettingsPage } from './pages/searches/matching-settings-page';
import { SearchDetailPage } from './pages/searches/search-detail-page';
import { SearchesPage } from './pages/searches/searches-page';
import { PlatformStatisticsPage } from './pages/statistics/statistics-page';
import { SuperAdminShell } from './shell/super-admin-shell';
import { SuperAdminRoutingModule } from './super-admin-routing-module';

@NgModule({
  declarations: [
    EstablishmentPage,
    EstablishmentsPage,
    MatchingSettingsPage,
    NewEstablishmentPage,
    PlatformStatisticsPage,
    SearchDetailPage,
    SearchesPage,
    SuperAdminAccountPage,
    SuperAdminShell,
  ],
  imports: [SharedModule, SuperAdminRoutingModule],
})
export class SuperAdminModule {}
