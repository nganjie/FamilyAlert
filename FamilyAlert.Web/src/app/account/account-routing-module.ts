import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { guestGuard } from '../core/auth/auth-guards';
import { ForgotPasswordPage } from './pages/forgot-password-page';
import { LoginPage } from './pages/login-page';
import { SetPasswordPage } from './pages/set-password-page';
import { AccountShell } from './shell/account-shell';

const routes: Routes = [
  {
    path: '',
    component: AccountShell,
    children: [
      {
        path: 'connexion',
        component: LoginPage,
        canMatch: [guestGuard],
        title: 'Connexion — FamilyAlert',
      },
      {
        path: 'activation',
        component: SetPasswordPage,
        data: { isActivation: true },
        title: 'Activer votre compte — FamilyAlert',
      },
      {
        path: 'nouveau-mot-de-passe',
        component: SetPasswordPage,
        title: 'Nouveau mot de passe — FamilyAlert',
      },
      {
        path: 'mot-de-passe-oublie',
        component: ForgotPasswordPage,
        title: 'Mot de passe oublié — FamilyAlert',
      },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class AccountRoutingModule {}
