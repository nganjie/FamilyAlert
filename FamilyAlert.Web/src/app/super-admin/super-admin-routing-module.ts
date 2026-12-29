import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SuperAdminAccountPage } from './pages/account/account-page';
import { EstablishmentPage } from './pages/establishments/establishment-page';
import { EstablishmentsPage } from './pages/establishments/establishments-page';
import { NewEstablishmentPage } from './pages/establishments/new-establishment-page';
import { MatchingSettingsPage } from './pages/searches/matching-settings-page';
import { SearchDetailPage } from './pages/searches/search-detail-page';
import { SearchesPage } from './pages/searches/searches-page';
import { PlatformStatisticsPage } from './pages/statistics/statistics-page';
import { SuperAdminShell } from './shell/super-admin-shell';

const routes: Routes = [
  {
    path: '',
    component: SuperAdminShell,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'etablissements' },
      {
        path: 'etablissements',
        component: EstablishmentsPage,
        title: 'Établissements — FamilyAlert',
      },
      {
        path: 'etablissements/nouveau',
        component: NewEstablishmentPage,
        title: 'Ajouter un établissement — FamilyAlert',
      },
      {
        path: 'etablissements/:id',
        component: EstablishmentPage,
        title: 'Établissement — FamilyAlert',
      },
      {
        path: 'recherches',
        title: 'Demandes de recherche — FamilyAlert',
        children: [
          { path: '', component: SearchesPage },
          { path: 'reglages', component: MatchingSettingsPage },
          { path: ':id', component: SearchDetailPage },
        ],
      },
      {
        path: 'chiffres',
        component: PlatformStatisticsPage,
        title: 'Chiffres — FamilyAlert',
      },
      { path: 'mon-compte', component: SuperAdminAccountPage, title: 'Mon compte — FamilyAlert' },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class SuperAdminRoutingModule {}
