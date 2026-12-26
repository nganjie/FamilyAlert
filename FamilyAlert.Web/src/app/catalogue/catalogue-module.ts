import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../shared/shared-module';
import { CataloguePage } from './catalogue-page';

@NgModule({
  declarations: [CataloguePage],
  imports: [
    SharedModule,
    RouterModule.forChild([
      { path: '', component: CataloguePage, title: 'Catalogue — FamilyAlert' },
    ]),
  ],
})
export class CatalogueModule {}
