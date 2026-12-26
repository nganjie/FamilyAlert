import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { Task } from '../../../core/api/task';
import { optionsOf, REGIONS } from '../../../shared/establishment-labels';
import { Page } from '../../../shared/page';
import {
  PublicEstablishment,
  ReleaseListItem,
  ReleasesApi,
  SITUATION_TONES,
} from '../../data-access/releases-api';
import { SearchesApi } from '../../data-access/searches-api';

const PAGE_SIZE = 12;

/** Critères dans l'adresse : le retour arrière et un lien partagé les retrouvent. */
interface Criteria {
  q: string;
  situation: string;
  region: string;
  etablissement: string;
  periode: string;
}

function read(params: ParamMap): Criteria {
  const value = (name: keyof Criteria) => params.get(name) ?? '';
  return {
    q: value('q'),
    situation: value('situation'),
    region: value('region'),
    etablissement: value('etablissement'),
    periode: value('periode'),
  };
}

/** Accueil du site : rechercher parmi les avis en cours. */
@Component({
  selector: 'fa-portal-page',
  standalone: false,
  templateUrl: './portal-page.html',
  styleUrl: './portal-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortalPage {
  private readonly api = inject(ReleasesApi);
  private readonly searches = inject(SearchesApi);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly tones = SITUATION_TONES;
  protected readonly regions = optionsOf(REGIONS);
  protected readonly situations = [
    { value: '', label: 'Tous les avis' },
    { value: 'living', label: 'Personnes hospitalisées' },
    { value: 'deceased', label: 'Personnes décédées' },
  ];
  protected readonly periods = [
    { value: '7', label: '7 derniers jours' },
    { value: '30', label: '30 derniers jours' },
    { value: '90', label: '3 derniers mois' },
  ];

  protected readonly loading = new Task<Page<ReleaseListItem>>();
  protected readonly establishments = signal<PublicEstablishment[]>([]);
  /** Une demande de recherche exige un SMS : rien ne s'affiche sans moyen d'en envoyer. */
  protected readonly canAsk = signal(false);
  protected readonly isFiltering = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group(
    read(this.route.snapshot.queryParamMap),
  );

  private readonly criteria = signal(read(this.route.snapshot.queryParamMap));
  private offset = 0;
  protected readonly filterCount = computed(() => {
    const { region, etablissement, periode } = this.criteria();
    return [region, etablissement, periode].filter(Boolean).length;
  });
  protected readonly isSearching = computed(() => Object.values(this.criteria()).some(Boolean));

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const criteria = read(params);
      this.criteria.set(criteria);
      this.form.reset(criteria);
      const page = Number(params.get('page'));
      this.offset = Number.isInteger(page) && page > 1 ? (page - 1) * PAGE_SIZE : 0;
      void this.load();
    });
    // Sans cette liste, le filtre manque ; la recherche fonctionne.
    this.searches.isOpen().then(
      (isOpen) => this.canAsk.set(isOpen),
      () => undefined,
    );
    this.api.establishments().then(
      (list) => this.establishments.set(list),
      () => undefined,
    );
  }

  protected load(): Promise<boolean> {
    const { q, situation, region, etablissement, periode } = this.criteria();
    return this.loading.run(() =>
      this.api.search({
        q,
        family: situation,
        region,
        establishment: etablissement,
        days: periode,
        offset: this.offset,
        limit: PAGE_SIZE,
      }),
    );
  }

  protected search(offset = 0): void {
    const criteria = this.form.getRawValue();
    const page = offset / PAGE_SIZE + 1;
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        q: criteria.q.trim() || null,
        situation: criteria.situation || null,
        region: criteria.region || null,
        etablissement: criteria.etablissement || null,
        periode: criteria.periode || null,
        page: page > 1 ? page : null,
      },
    });
  }

  protected clear(): void {
    this.form.reset({ q: '', situation: '', region: '', etablissement: '', periode: '' });
    this.search();
  }
}
