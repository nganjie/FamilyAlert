import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Premier élément d'un cadre : évite de parcourir le menu au clavier. */
@Component({
  selector: 'fa-skip-link',
  standalone: false,
  template: `<a class="btn" href="#contenu" (click)="skip($event)">Aller au contenu</a>`,
  styleUrl: './skip-link.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SkipLink {
  protected skip(event: Event): void {
    // L'adresse de base du site ferait quitter la page.
    event.preventDefault();
    document.getElementById('contenu')?.focus();
  }
}
