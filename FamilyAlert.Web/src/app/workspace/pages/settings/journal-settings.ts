import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { actionsOf, daysOf, JournalPage, TOPICS } from '../../data-access/journal';
import { JournalApi } from '../../data-access/journal-api';

/** Lignes montrées d'emblée pour une action qui en a beaucoup. */
const SHORT = 4;

@Component({
  selector: 'fa-journal-settings',
  standalone: false,
  templateUrl: './journal-settings.html',
  styleUrl: './journal-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class JournalSettings {
  private readonly api = inject(JournalApi);
  private request = 0;

  protected readonly auth = inject(AuthService);
  protected readonly topics = TOPICS;
  protected readonly short = SHORT;
  protected readonly loading = new Task<JournalPage>();
  protected readonly loadingMore = new Task();
  protected readonly days = computed(() => daysOf(actionsOf(this.loading.value()?.entries ?? [])));
  protected readonly actors = computed(() => this.loading.value()?.actors ?? []);
  protected readonly filter = inject(NonNullableFormBuilder).group({
    topic: [''],
    actor: [''],
    from: [''],
    to: [''],
  });

  constructor() {
    void this.load();
  }

  protected async load(): Promise<void> {
    const request = ++this.request;
    this.loadingMore.reset();
    await this.loading.run(async () => {
      const page = await this.api.search(this.filter.getRawValue());
      return request === this.request ? page : this.loading.value()!;
    });
  }

  protected async more(): Promise<void> {
    const request = this.request;
    const { entries } = this.loading.value()!;
    await this.loadingMore.run(async () => {
      const page = await this.api.search({
        ...this.filter.getRawValue(),
        before: entries[entries.length - 1].id,
      });
      // Un filtre changé entre-temps a déjà lancé une autre lecture.
      if (request === this.request) {
        await this.loading.run(() =>
          Promise.resolve({ ...page, entries: [...entries, ...page.entries] }),
        );
      }
    });
  }
}
