import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { EstablishmentRequestPage } from './pages/establishment-request/establishment-request-page';
import { FeedbackPage } from './pages/feedback/feedback-page';
import { PortalPage } from './pages/portal/portal-page';
import { ReleasePage } from './pages/release/release-page';
import { PublicShell } from './shell/public-shell';

const routes: Routes = [
  {
    path: '',
    component: PublicShell,
    children: [
      {
        path: '',
        component: PortalPage,
        title: 'Rechercher un proche — FamilyAlert',
      },
      { path: 'avis/:code', component: ReleasePage, title: 'Avis — FamilyAlert' },
      {
        path: 'avis/:code/information',
        component: FeedbackPage,
        title: "J'ai une information — FamilyAlert",
      },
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
