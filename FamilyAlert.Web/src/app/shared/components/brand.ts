import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Logo provisoire et nom. Le logo se remplace ici et dans `public/favicon.svg`. */
@Component({
  selector: 'fa-brand',
  standalone: false,
  template: `<span class="mark"><svg faIcon="heart-handshake"></svg></span>FamilyAlert`,
  styleUrl: './brand.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Brand {}
