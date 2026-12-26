import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Première lettre du premier et du dernier mot, ou les deux premières d'un mot seul. */
export function initialsOf(name: string): string {
  const words = name.trim().split(/\s+/);
  const letters = words.length > 1 ? words[0][0] + words.at(-1)![0] : words[0].slice(0, 2);
  return letters.toUpperCase() || '?';
}

/** Initiales d'une personne. Décoratif : son nom est toujours écrit à côté. */
@Component({
  selector: 'fa-initials',
  standalone: false,
  template: '{{ letters() }}',
  styleUrl: './initials.scss',
  host: { 'aria-hidden': 'true' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Initials {
  readonly name = input.required<string>();
  protected readonly letters = computed(() => initialsOf(this.name()));
}
