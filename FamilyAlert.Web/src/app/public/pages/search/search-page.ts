import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { NAME, PHONE, readyToSend } from '../../../shared/forms';
import { PageTags } from '../../data-access/page-tags';
import { RELATIONSHIPS } from '../../data-access/releases-api';
import { SearchSessions } from '../../data-access/search-sessions';
import { SearchesApi, SearchSession } from '../../data-access/searches-api';
import { createPersonForm, isTooVague, readPerson } from './person-form';

type Step = 'person' | 'requester' | 'code' | 'done';

/** « Je cherche un proche » : décrire la personne, se présenter, vérifier son téléphone. */
@Component({
  selector: 'fa-search-page',
  standalone: false,
  templateUrl: './search-page.html',
  styleUrl: './search-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchPage {
  private readonly api = inject(SearchesApi);
  private readonly sessions = inject(SearchSessions);
  private readonly forms = inject(NonNullableFormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private id = '';

  protected readonly relationships = RELATIONSHIPS;
  protected readonly loading = new Task<{ isOpen: boolean }>();
  protected readonly sending = new Task();
  protected readonly resending = new Task();
  protected readonly step = signal<Step>('person');
  protected readonly isVague = signal(false);
  protected readonly isResent = signal(false);
  protected readonly result = signal<SearchSession | null>(null);
  protected readonly position = computed(
    () => ['person', 'requester', 'code', 'done'].indexOf(this.step()) + 1,
  );
  protected readonly steps = ['La personne', 'Vous', 'Le code'];
  protected readonly person = createPersonForm(this.forms);
  protected readonly requester = this.forms.group({
    relationship: ['', Validators.required],
    name: ['', NAME],
    phone: ['', PHONE],
    consent: [false, Validators.requiredTrue],
    website: [''],
  });
  protected readonly codeForm = this.forms.group({
    code: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
  });

  constructor() {
    const tags = inject(PageTags);
    tags.describe(
      'Je cherche un proche — FamilyAlert',
      'Décrivez un proche dont vous êtes sans nouvelles. Les établissements inscrits comparent votre demande à leurs dossiers.',
      `${location.origin}/je-cherche`,
    );
    inject(DestroyRef).onDestroy(() => tags.clear());
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(async () => ({ isOpen: await this.api.isOpen() }));
  }

  protected describe(event: Event): void {
    const isVague = isTooVague(readPerson(this.person));
    if (readyToSend(this.person, event)) {
      this.isVague.set(isVague);
      if (!isVague) {
        this.go('requester');
      }
    }
  }

  protected go(step: Step): void {
    this.sending.reset();
    this.step.set(step);
    // Le titre de l'étape est annoncé, et le haut du formulaire redevient visible.
    setTimeout(() => this.host.querySelector<HTMLElement>('h1')?.focus());
  }

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.requester, event)) {
      return;
    }

    const isDone = await this.sending.run(async () => {
      this.id = (
        await this.api.submit({
          ...this.requester.getRawValue(),
          person: readPerson(this.person),
        })
      ).id;
    });
    if (isDone) {
      this.codeForm.reset();
      this.isResent.set(false);
      this.go('code');
    }
  }

  protected async resend(): Promise<void> {
    this.isResent.set(false);
    this.isResent.set(await this.resending.run(() => this.api.resendCode(this.id)));
  }

  protected async confirm(event: Event): Promise<void> {
    if (!readyToSend(this.codeForm, event)) {
      return;
    }

    const isDone = await this.sending.run(async () => {
      const result = await this.api.confirm(this.id, this.codeForm.getRawValue().code);
      this.sessions.set(result.tracking_code, result.session);
      this.result.set(result);
    });
    if (isDone) {
      this.go('done');
    }
  }
}
