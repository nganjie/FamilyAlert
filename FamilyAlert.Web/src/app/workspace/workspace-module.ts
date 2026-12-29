import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { AccountPage } from './pages/account/account-page';
import { CaseAlerts } from './pages/cases/case-alerts';
import { CaseChannelsPanel } from './pages/cases/case-channels';
import { CasePage } from './pages/cases/case-page';
import { CasePublication } from './pages/cases/case-publication';
import { CaseQuiet } from './pages/cases/case-quiet';
import { CaseRows } from './pages/cases/case-rows';
import { CaseSheetPage } from './pages/cases/case-sheet-page';
import { CasesPage } from './pages/cases/cases-page';
import { ReviewPage } from './pages/cases/review-page';
import { CallFormPage } from './pages/feedback/call-form-page';
import { CallsPage } from './pages/feedback/calls-page';
import { FeedbackList } from './pages/feedback/feedback-list';
import { WorkspaceHomePage } from './pages/home/home-page';
import { MatchPage } from './pages/matches/match-page';
import { MatchRows } from './pages/matches/match-rows';
import { MatchesPage } from './pages/matches/matches-page';
import { CaseStagePanel } from './pages/cases/case-stage';
import { CaseTypePage } from './pages/settings/case-type-page';
import { CaseTypesSettings } from './pages/settings/case-types-settings';
import { EstablishmentSettings } from './pages/settings/establishment-settings';
import { JournalSettings } from './pages/settings/journal-settings';
import { MediaSettings } from './pages/settings/media-settings';
import { RolesSettings } from './pages/settings/roles-settings';
import { SettingsPage } from './pages/settings/settings-page';
import { UserForm } from './pages/settings/user-form';
import { UsersSettings } from './pages/settings/users-settings';
import { StatisticsPage } from './pages/statistics/statistics-page';
import { WorkspaceShell } from './shell/workspace-shell';
import { WorkspaceRoutingModule } from './workspace-routing-module';

@NgModule({
  declarations: [
    AccountPage,
    CallFormPage,
    CallsPage,
    CaseAlerts,
    CaseChannelsPanel,
    CasePage,
    CasePublication,
    CaseQuiet,
    CaseRows,
    CaseSheetPage,
    CasesPage,
    CaseStagePanel,
    CaseTypePage,
    CaseTypesSettings,
    EstablishmentSettings,
    FeedbackList,
    JournalSettings,
    MatchesPage,
    MatchPage,
    MatchRows,
    MediaSettings,
    ReviewPage,
    RolesSettings,
    SettingsPage,
    StatisticsPage,
    UserForm,
    UsersSettings,
    WorkspaceHomePage,
    WorkspaceShell,
  ],
  imports: [SharedModule, WorkspaceRoutingModule],
})
export class WorkspaceModule {}
