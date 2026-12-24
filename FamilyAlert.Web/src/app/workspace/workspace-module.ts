import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { WorkspaceHomePage } from './pages/home/home-page';
import { WorkspaceRoutingModule } from './workspace-routing-module';

@NgModule({
  declarations: [WorkspaceHomePage],
  imports: [SharedModule, WorkspaceRoutingModule],
})
export class WorkspaceModule {}
