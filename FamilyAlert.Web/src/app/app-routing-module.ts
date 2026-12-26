import { NgModule } from '@angular/core';
import { RouterModule, Routes, UrlMatcher } from '@angular/router';
import { catalogueRoutes } from './catalogue-routes';
import { superAdminGuard, workspaceGuard } from './core/auth/auth-guards';

const ACCOUNT_PAGES = ['connexion', 'activation', 'nouveau-mot-de-passe', 'mot-de-passe-oublie'];

/** Les pages de compte ont des adresses courtes, à la racine, mais un module à part. */
const accountMatcher: UrlMatcher = (segments) =>
  segments.length === 1 && ACCOUNT_PAGES.includes(segments[0].path) ? { consumed: [] } : null;

/** Chaque espace est téléchargé à la demande : le public ne charge jamais le code des établissements. */
export const routes: Routes = [
  ...catalogueRoutes,
  {
    path: 'espace',
    canMatch: [workspaceGuard],
    loadChildren: () => import('./workspace/workspace-module').then((m) => m.WorkspaceModule),
  },
  {
    path: 'superadmin',
    canMatch: [superAdminGuard],
    loadChildren: () => import('./super-admin/super-admin-module').then((m) => m.SuperAdminModule),
  },
  {
    matcher: accountMatcher,
    loadChildren: () => import('./account/account-module').then((m) => m.AccountModule),
  },
  {
    path: '',
    loadChildren: () => import('./public/public-module').then((m) => m.PublicModule),
  },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes, { scrollPositionRestoration: 'enabled' })],
  exports: [RouterModule],
})
export class AppRoutingModule {}
