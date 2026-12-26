import { Directive, effect, ElementRef, inject, input } from '@angular/core';
import { IconName, ICONS } from '../icons';

const SVG = 'http://www.w3.org/2000/svg';

/**
 * Icône Lucide : `<svg faIcon="house"></svg>`. Toujours masquée aux lecteurs d'écran : le texte, ou l'`aria-label` du
 * bouton, dit ce qu'elle montre.
 */
@Directive({
  selector: 'svg[faIcon]',
  standalone: false,
  host: {
    class: 'icon',
    viewBox: '0 0 24 24',
    fill: 'none',
    stroke: 'currentColor',
    'stroke-width': '2',
    'stroke-linecap': 'round',
    'stroke-linejoin': 'round',
    'aria-hidden': 'true',
  },
})
export class Icon {
  readonly faIcon = input.required<IconName>();

  constructor() {
    const host = inject<ElementRef<SVGElement>>(ElementRef).nativeElement;
    effect(() => {
      const shapes = ICONS[this.faIcon()].map(([tag, attributes]) => {
        const shape = document.createElementNS(SVG, tag);
        Object.entries(attributes).forEach(([key, value]) =>
          shape.setAttribute(key, String(value)),
        );
        return shape;
      });
      host.replaceChildren(...shapes);
    });
  }
}
