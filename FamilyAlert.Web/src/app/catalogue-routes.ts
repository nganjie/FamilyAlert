import { Routes } from '@angular/router';

/** Catalogue des éléments d'interface, en développement seulement. */
export const catalogueRoutes: Routes = [
  {
    path: 'catalogue',
    loadChildren: () => import('./catalogue/catalogue-module').then((m) => m.CatalogueModule),
  },
];
