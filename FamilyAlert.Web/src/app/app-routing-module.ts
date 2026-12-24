import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

/** Chaque espace est téléchargé à la demande : le public ne charge jamais le code des établissements. */
export const routes: Routes = [
  {
    path: 'espace',
    loadChildren: () => import('./workspace/workspace-module').then((m) => m.WorkspaceModule),
  },
  {
    path: 'superadmin',
    loadChildren: () => import('./super-admin/super-admin-module').then((m) => m.SuperAdminModule),
  },
  {
    path: '',
    loadChildren: () => import('./public/public-module').then((m) => m.PublicModule),
  },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
