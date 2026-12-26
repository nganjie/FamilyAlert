import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { permissionGuard } from '../core/auth/auth-guards';
import { AccountPage } from './pages/account/account-page';
import { WorkspaceHomePage } from './pages/home/home-page';
import { CaseTypePage } from './pages/settings/case-type-page';
import { CaseTypesSettings } from './pages/settings/case-types-settings';
import { EstablishmentSettings } from './pages/settings/establishment-settings';
import { RolesSettings } from './pages/settings/roles-settings';
import { SettingsPage } from './pages/settings/settings-page';
import { UsersSettings } from './pages/settings/users-settings';
import { WorkspaceShell } from './shell/workspace-shell';

const routes: Routes = [
  {
    path: '',
    component: WorkspaceShell,
    children: [
      { path: '', component: WorkspaceHomePage, title: 'Accueil — FamilyAlert' },
      { path: 'mon-compte', component: AccountPage, title: 'Mon compte — FamilyAlert' },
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
          { path: 'etablissement', component: EstablishmentSettings },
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
