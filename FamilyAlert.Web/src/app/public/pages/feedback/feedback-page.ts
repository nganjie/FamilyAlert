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
import { Task } from '../../../core/api/task';
import { readablePhone } from '../../../shared/components/notice';
import { NAME, PHONE, readyToSend } from '../../../shared/forms';
import { PageTags } from '../../data-access/page-tags';
import { ReleasePageData, ReleasesApi } from '../../data-access/releases-api';

/** « J'ai une information » : un message pour l'établissement, sans compte ni promesse. */
@Component({
  selector: 'fa-feedback-page',
  standalone: false,
  templateUrl: './feedback-page.html',
  styleUrl: './feedback-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FeedbackPage {
  private readonly api = inject(ReleasesApi);

  protected readonly code = inject(ActivatedRoute).snapshot.paramMap.get('code')!;
  protected readonly relationships = [
    { value: 'family', label: 'De la famille' },
    { value: 'friend', label: 'Un ami ou une amie' },
    { value: 'neighbour', label: 'Un voisin ou une voisine' },
    { value: 'colleague', label: 'Un ou une collègue' },
    { value: 'other', label: 'Autre' },
  ];
  protected readonly loading = new Task<ReleasePageData>();
  protected readonly sending = new Task();
  protected readonly isSent = signal(false);
  protected readonly release = computed(() => this.loading.value()?.release);
  protected readonly contact = computed(
    () => this.release()?.content ?? this.loading.value()?.contact,
  );
  protected readonly phone = computed(() =>
    readablePhone(this.contact()?.establishment_phone ?? ''),
  );
  protected readonly form = inject(NonNullableFormBuilder).group({
    relationship: ['', Validators.required],
    message: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(500)]],
    name: ['', NAME],
    phone: ['', PHONE],
    consent: [false, Validators.requiredTrue],
    website: [''],
  });

  constructor() {
    const tags = inject(PageTags);
    tags.hide("J'ai une information — FamilyAlert");
    inject(DestroyRef).onDestroy(() => tags.clear());
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.get(this.code));
  }

  protected async submit(event: Event): Promise<void> {
    if (readyToSend(this.form, event)) {
      const body = this.form.getRawValue();
      this.isSent.set(await this.sending.run(() => this.api.inform(this.code, body)));
    }
  }
}
