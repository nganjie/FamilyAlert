import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { optionsOf } from '../../../shared/establishment-labels';
import { Page } from '../../../shared/page';
import { SEARCH_STATUS_LABELS, SEARCH_STATUS_TONES, SearchStatus } from '../../../shared/searches';
import {
  SearchListItem,
  SearchModerationApi,
  SearchOverview,
} from '../../data-access/searches-api';

/** Demandes de recherche des visiteurs, celles qui sont signalées, et l'utilité du moteur. */
@Component({
  selector: 'fa-searches-page',
  standalone: false,
  templateUrl: './searches-page.html',
  styleUrl: '../establishments/establishments-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchesPage {
  private readonly api = inject(SearchModerationApi);
  private offset = 0;

  protected readonly labels = SEARCH_STATUS_LABELS;
  protected readonly tones = SEARCH_STATUS_TONES;
  protected readonly choices: { value: SearchStatus | '' | 'reported'; label: string }[] = [
    { value: '', label: 'Toutes' },
    { value: 'reported', label: 'Signalées' },
    ...optionsOf(SEARCH_STATUS_LABELS),
  ];
  protected readonly loading = new Task<Page<SearchListItem>>();
  protected readonly counting = new Task<SearchOverview>();
  protected readonly filter = inject(NonNullableFormBuilder).group({
    q: [''],
    status: ['' as SearchStatus | '' | 'reported'],
  });
  protected readonly stats = computed(() => {
    const data = this.counting.value()!;
    return [
      { label: 'Demandes en cours', value: data.active, icon: 'search' as const, tone: 'teal' },
      {
        label: 'Personnes retrouvées',
        value: data.resolved,
        icon: 'heart-handshake' as const,
        tone: 'sky',
      },
      {
        label: 'Demandes signalées',
        value: data.reported,
        icon: 'triangle-alert' as const,
        tone: data.reported > 0 ? 'coral' : 'neutral',
      },
      {
        label: 'Pistes proposées',
        detail: data.judged > 0 ? `${data.plausible} plausibles sur ${data.judged} examinées` : '',
        value: data.proposals,
        icon: 'link' as const,
        tone: 'amber',
      },
    ];
  });

  constructor() {
    void this.load();
    void this.counting.run(() => this.api.overview());
  }

  protected load(offset = this.offset): Promise<boolean> {
    this.offset = offset;
    const { q, status } = this.filter.getRawValue();
    const isReported = status === 'reported';
    return this.loading.run(() => this.api.search(q, isReported ? '' : status, isReported, offset));
  }
}
