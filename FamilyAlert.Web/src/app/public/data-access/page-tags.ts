import { DOCUMENT, inject, Injectable } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';

/** Balises lues par les moteurs de recherche. À remettre à zéro en quittant la page. */
@Injectable({ providedIn: 'root' })
export class PageTags {
  private readonly document = inject(DOCUMENT);
  private readonly meta = inject(Meta);
  private readonly title = inject(Title);

  describe(title: string, description: string, url: string): void {
    this.clear();
    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    const link = this.document.createElement('link');
    link.rel = 'canonical';
    link.href = url;
    this.document.head.append(link);
  }

  /** Demande aux moteurs d'oublier la page. */
  hide(title: string): void {
    this.clear();
    this.title.setTitle(title);
    this.meta.updateTag({ name: 'robots', content: 'noindex' });
  }

  clear(): void {
    this.meta.removeTag('name="description"');
    this.meta.removeTag('name="robots"');
    this.document.head.querySelector('link[rel="canonical"]')?.remove();
  }
}
