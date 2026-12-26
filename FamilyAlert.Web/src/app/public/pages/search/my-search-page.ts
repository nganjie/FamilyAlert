import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { Task } from '../../../core/api/task';
import { readyToSend } from '../../../shared/forms';
import { describe, SEARCH_STATUS_LABELS, SEARCH_STATUS_TONES } from '../../../shared/searches';
import { ToastService } from '../../../shared/toast-service';
import { PageTags } from '../../data-access/page-tags';
import { SearchSessions } from '../../data-access/search-sessions';
import { MySearch, SearchAction, SearchesApi } from '../../data-access/searches-api';
import { createPersonForm, fillPerson, isTooVague, readPerson } from './person-form';

/** Suivi d'une demande par la personne qui l'a faite, après un code SMS. */
@Component({
  selector: 'fa-my-search-page',
  standalone: false,
  templateUrl: './my-search-page.html',
  styleUrl: './my-search-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MySearchPage {
  private readonly api = inject(SearchesApi);
  private readonly sessions = inject(SearchSessions);
  private readonly toast = inject(ToastService);
  private readonly forms = inject(NonNullableFormBuilder);
  private readonly trackingCode = inject(ActivatedRoute).snapshot.paramMap.get('code')!;

  protected readonly labels = SEARCH_STATUS_LABELS;
  protected readonly tones = SEARCH_STATUS_TONES;
  protected readonly loading = new Task<MySearch>();
  protected readonly acting = new Task();
  /** Vide : la demande est ouverte ou se charge. */
  protected readonly access = signal<'ask' | 'code' | null>(null);
  protected readonly hasExpired = signal(false);
  protected readonly isEditing = signal(false);
  protected readonly isVague = signal(false);
  protected readonly action = signal<SearchAction | null>(null);
  protected readonly search = signal<MySearch | null>(null);
  protected readonly rows = computed(() => describe(this.search()!.person));
  protected readonly person = createPersonForm(this.forms);
  protected readonly codeForm = this.forms.group({
    code: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
  });

  constructor() {
    const tags = inject(PageTags);
    tags.hide('Ma recherche — FamilyAlert');
    inject(DestroyRef).onDestroy(() => tags.clear());
    void this.load();
  }

  protected async load(): Promise<void> {
    const session = this.sessions.get(this.trackingCode);
    if (!session) {
      this.access.set('ask');
      return;
    }

    if (await this.loading.run(() => this.withSession((s) => this.api.mine(s)))) {
      this.search.set(this.loading.value());
      this.access.set(null);
    }
  }

  protected async sendCode(): Promise<void> {
    if (await this.acting.run(() => this.api.sendTrackingCode(this.trackingCode))) {
      this.hasExpired.set(false);
      this.codeForm.reset();
      this.access.set('code');
    }
  }

  protected async enter(event: Event): Promise<void> {
    if (!readyToSend(this.codeForm, event)) {
      return;
    }

    const isDone = await this.acting.run(async () => {
      const { session } = await this.api.openSession(
        this.trackingCode,
        this.codeForm.getRawValue().code,
      );
      this.sessions.set(this.trackingCode, session);
    });
    if (isDone) {
      this.access.set(null);
      await this.load();
    }
  }

  protected edit(): void {
    this.acting.reset();
    this.isVague.set(false);
    fillPerson(this.person, this.search()!.person);
    this.isEditing.set(true);
  }

  protected async save(event: Event): Promise<void> {
    const person = readPerson(this.person);
    if (!readyToSend(this.person, event)) {
      return;
    }

    this.isVague.set(isTooVague(person));
    if (
      !this.isVague() &&
      (await this.change((s) => this.api.update(s, person, this.search()!.version)))
    ) {
      this.isEditing.set(false);
      this.toast.show('Description enregistrée. Une nouvelle comparaison est lancée.');
    }
  }

  protected open(action: SearchAction | null): void {
    this.acting.reset();
    this.action.set(action);
  }

  protected async act(): Promise<void> {
    if (await this.change((s) => this.api.act(s, this.action()!))) {
      this.action.set(null);
    }
  }

  private change(work: (session: string) => Promise<MySearch>): Promise<boolean> {
    return this.acting.run(async () => {
      this.search.set(await this.withSession(work));
    });
  }

  /** Une session dure 30 minutes : au-delà, un nouveau code est demandé, sans perdre la page. */
  private async withSession(work: (session: string) => Promise<MySearch>): Promise<MySearch> {
    try {
      return await work(this.sessions.get(this.trackingCode) ?? '');
    } catch (error) {
      if (ApiError.from(error).code === 'search.session_expired') {
        this.sessions.clear(this.trackingCode);
        this.hasExpired.set(true);
        this.action.set(null);
        this.isEditing.set(false);
        this.access.set('ask');
      }

      throw error;
    }
  }
}
