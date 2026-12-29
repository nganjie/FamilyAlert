import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { permissionGuard } from '../core/auth/auth-guards';
import { AccountPage } from './pages/account/account-page';
import { CasePage } from './pages/cases/case-page';
import { CaseSheetPage, leaveSheetGuard } from './pages/cases/case-sheet-page';
import { CasesPage } from './pages/cases/cases-page';
import { ReviewPage } from './pages/cases/review-page';
import { CallFormPage } from './pages/feedback/call-form-page';
import { CallsPage } from './pages/feedback/calls-page';
import { WorkspaceHomePage } from './pages/home/home-page';
import { MatchPage } from './pages/matches/match-page';
import { MatchesPage } from './pages/matches/matches-page';
import { CaseTypePage } from './pages/settings/case-type-page';
import { CaseTypesSettings } from './pages/settings/case-types-settings';
import { EstablishmentSettings } from './pages/settings/establishment-settings';
import { JournalSettings } from './pages/settings/journal-settings';
import { MediaSettings } from './pages/settings/media-settings';
import { RolesSettings } from './pages/settings/roles-settings';
import { SettingsPage } from './pages/settings/settings-page';
import { UsersSettings } from './pages/settings/users-settings';
import { StatisticsPage } from './pages/statistics/statistics-page';
import { WorkspaceShell } from './shell/workspace-shell';

const routes: Routes = [
  {
    path: '',
    component: WorkspaceShell,
    children: [
      { path: '', component: WorkspaceHomePage, title: 'Accueil — FamilyAlert' },
      { path: 'mon-compte', component: AccountPage, title: 'Mon compte — FamilyAlert' },
      {
        path: 'dossiers',
        canMatch: [permissionGuard('read_cases')],
        title: 'Dossiers — FamilyAlert',
        children: [
          { path: '', component: CasesPage },
          {
            path: 'nouveau',
            component: CaseSheetPage,
            canMatch: [permissionGuard('edit_cases')],
            canDeactivate: [leaveSheetGuard],
            title: 'Nouveau cas — FamilyAlert',
          },
          { path: ':id', component: CasePage },
          { path: ':id/valider', component: ReviewPage, title: 'Avis à valider — FamilyAlert' },
          {
            path: ':id/modifier',
            component: CaseSheetPage,
            canMatch: [permissionGuard('edit_cases')],
            canDeactivate: [leaveSheetGuard],
          },
        ],
      },
      {
        path: 'appels',
        canMatch: [permissionGuard('read_cases')],
        title: 'Appels — FamilyAlert',
        children: [
          { path: '', component: CallsPage },
          {
            path: 'nouveau',
            component: CallFormPage,
            canMatch: [permissionGuard('record_feedback')],
            title: 'Nouvel appel — FamilyAlert',
          },
        ],
      },
      {
        path: 'pistes',
        canMatch: [permissionGuard('review_matches')],
        title: 'Pistes — FamilyAlert',
        children: [
          { path: '', component: MatchesPage },
          { path: ':id', component: MatchPage, title: 'Piste à examiner — FamilyAlert' },
        ],
      },
      {
        path: 'resultats',
        component: StatisticsPage,
        canMatch: [permissionGuard('read_cases', 'administer')],
        title: 'Résultats — FamilyAlert',
      },
      {
        path: 'reglages',
        component: SettingsPage,
        canMatch: [permissionGuard('administer')],
        title: 'Réglages — FamilyAlert',
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'utilisateurs' },
          { path: 'utilisateurs', component: UsersSettings },
          { path: 'roles', component: RolesSettings },
          { path: 'types-de-cas', component: CaseTypesSettings },
          { path: 'types-de-cas/:id', component: CaseTypePage },
          { path: 'medias', component: MediaSettings },
          { path: 'etablissement', component: EstablishmentSettings },
          { path: 'journal', component: JournalSettings },
        ],
      },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class WorkspaceRoutingModule {}
