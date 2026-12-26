import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { EstablishmentRequestPage } from './pages/establishment-request/establishment-request-page';
import { PublicHomePage } from './pages/home/home-page';
import { PublicShell } from './shell/public-shell';

const routes: Routes = [
  {
    path: '',
    component: PublicShell,
    children: [
      { path: '', component: PublicHomePage, title: 'FamilyAlert' },
      {
        path: 'inscrire-un-etablissement',
        component: EstablishmentRequestPage,
        title: 'Inscrire un établissement — FamilyAlert',
      },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class PublicRoutingModule {}
