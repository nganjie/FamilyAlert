import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SuperAdminAccountPage } from './pages/account/account-page';
import { EstablishmentPage } from './pages/establishments/establishment-page';
import { EstablishmentsPage } from './pages/establishments/establishments-page';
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
        path: 'etablissements/:id',
        component: EstablishmentPage,
        title: 'Établissement — FamilyAlert',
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
