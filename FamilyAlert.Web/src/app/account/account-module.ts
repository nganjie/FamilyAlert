import { NgModule } from '@angular/core';
import { SharedModule } from '../shared/shared-module';
import { AccountRoutingModule } from './account-routing-module';
import { ForgotPasswordPage } from './pages/forgot-password-page';
import { LoginPage } from './pages/login-page';
import { SetPasswordPage } from './pages/set-password-page';

@NgModule({
  declarations: [ForgotPasswordPage, LoginPage, SetPasswordPage],
  imports: [SharedModule, AccountRoutingModule],
})
export class AccountModule {}
