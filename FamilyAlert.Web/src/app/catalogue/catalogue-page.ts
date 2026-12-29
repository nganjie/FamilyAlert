import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { Task } from '../core/api/task';
import { ToastService } from '../shared/toast-service';
import { Tone } from '../shared/tone';

@Component({
  selector: 'fa-catalogue-page',
  standalone: false,
  templateUrl: './catalogue-page.html',
  styleUrl: './catalogue-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CataloguePage {
  protected readonly toast = inject(ToastService);

  protected readonly colors = [
    'background',
    'surface',
    'surface-soft',
    'ink',
    'ink-muted',
    'line',
    'control-line',
    'brand',
    'brand-strong',
    'brand-soft',
    'danger',
    'danger-soft',
  ];
  protected readonly texts = [
    'hero',
    'title',
    'heading',
    'figure',
    'reading',
    'body',
    'small',
    'label',
  ];
  protected readonly tones: { tone: Tone; label: string }[] = [
    { tone: 'teal', label: 'En ligne' },
    { tone: 'amber', label: 'À valider' },
    { tone: 'sky', label: 'À publier' },
    { tone: 'coral', label: 'À corriger' },
    { tone: 'neutral', label: 'Clôturé' },
  ];
  protected readonly filled = new FormControl('Personne fictive', { nonNullable: true });
  protected readonly wrong = new FormControl('', {
    nonNullable: true,
    validators: Validators.required,
  });
  protected readonly secret = new FormControl('une phrase fictive', { nonNullable: true });
  protected readonly isConfirming = signal(false);
  protected readonly loading = new Task<string>();
  protected readonly failing = new Task<string>();
  protected readonly notice = {
    title: "Recherche des proches d'une femme d'environ 40 ans",
    body: "Texte de l'avis.",
    reference: 'HF-2026-0001',
    establishment_name: 'Hôpital fictif',
    establishment_city: 'Douala',
    establishment_phone: '+237600000000',
  };
  protected readonly meta = { offset: 20, limit: 20, total: 57 };

  constructor() {
    this.wrong.markAsTouched();
    void this.loading.run(() => new Promise(() => undefined));
    void this.failing.run(() => Promise.reject(new Error()));
  }
}
