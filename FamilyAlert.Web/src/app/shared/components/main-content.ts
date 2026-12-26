import {
  afterNextRender,
  DestroyRef,
  Directive,
  ElementRef,
  inject,
  Injector,
} from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';

/** Contenu principal d'un cadre. Après un changement de page, le focus y revient pour que la page soit lue. */
@Directive({
  selector: 'main[faMain]',
  standalone: false,
  host: { id: 'contenu', tabindex: '-1' },
})
export class MainContent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    const injector = inject(Injector);
    let page: string | null = null;
    const subscription = inject(Router).events.subscribe((event) => {
      if (!(event instanceof NavigationEnd)) {
        return;
      }

      const next = event.urlAfterRedirects.split(/[?#]/)[0];
      if (page !== null && page !== next) {
        // Après l'affichage : tant que le menu est ouvert, la page ne peut pas recevoir le focus.
        afterNextRender(() => this.host.focus({ preventScroll: true }), { injector });
      }

      page = next;
    });
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }
}
