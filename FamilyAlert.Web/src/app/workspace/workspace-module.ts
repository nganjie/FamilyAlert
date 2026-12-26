import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { AccountPage } from './pages/account/account-page';
import { CaseAlerts } from './pages/cases/case-alerts';
import { CasePage } from './pages/cases/case-page';
import { CasePublication } from './pages/cases/case-publication';
import { CaseRows } from './pages/cases/case-rows';
import { CaseSheetPage } from './pages/cases/case-sheet-page';
import { CasesPage } from './pages/cases/cases-page';
import { ReviewPage } from './pages/cases/review-page';
import { WorkspaceHomePage } from './pages/home/home-page';
import { CaseTypePage } from './pages/settings/case-type-page';
import { CaseTypesSettings } from './pages/settings/case-types-settings';
import { EstablishmentSettings } from './pages/settings/establishment-settings';
import { RolesSettings } from './pages/settings/roles-settings';
import { SettingsPage } from './pages/settings/settings-page';
import { UserForm } from './pages/settings/user-form';
import { UsersSettings } from './pages/settings/users-settings';
import { WorkspaceShell } from './shell/workspace-shell';
import { WorkspaceRoutingModule } from './workspace-routing-module';

@NgModule({
  declarations: [
    AccountPage,
    CaseAlerts,
    CasePage,
    CasePublication,
    CaseRows,
    CaseSheetPage,
    CasesPage,
    CaseTypePage,
    CaseTypesSettings,
    EstablishmentSettings,
    ReviewPage,
    RolesSettings,
    SettingsPage,
    UserForm,
    UsersSettings,
    WorkspaceHomePage,
    WorkspaceShell,
  ],
  imports: [SharedModule, WorkspaceRoutingModule],
})
export class WorkspaceModule {}
