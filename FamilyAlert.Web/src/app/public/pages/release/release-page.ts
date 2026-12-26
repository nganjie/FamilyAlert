import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ApiError } from '../../../core/api/api-error';
import { Task } from '../../../core/api/task';
import { readablePhone } from '../../../shared/components/notice';
import { releaseUrl } from '../../../shared/release-url';
import { ToastService } from '../../../shared/toast-service';
import { PageTags } from '../../data-access/page-tags';
import { AudienceCounter } from '../../data-access/audience-counter';
import {
  CountKind,
  ReleasePageData,
  ReleasesApi,
  SITUATION_TONES,
} from '../../data-access/releases-api';

const DESCRIPTION_LENGTH = 160;

/** Page publique d'un avis : le texte validé tant qu'il est en cours, sinon le seul contact. */
@Component({
  selector: 'fa-release-page',
  standalone: false,
  templateUrl: './release-page.html',
  styleUrl: './release-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReleasePage {
  private readonly api = inject(ReleasesApi);
  private readonly counter = inject(AudienceCounter);
  private readonly tags = inject(PageTags);
  private readonly toast = inject(ToastService);

  protected readonly tones = SITUATION_TONES;
  /** Fenêtre de partage du téléphone, si le navigateur en a une. */
  protected readonly canShare = 'share' in navigator;
  protected readonly loading = new Task<ReleasePageData>();
  protected readonly isUnknown = signal(false);
  private readonly code = signal('');
  protected readonly url = computed(() => releaseUrl(this.code()));
  protected readonly release = computed(() => this.loading.value()?.release);
  protected readonly contact = computed(
    () => this.release()?.content ?? this.loading.value()?.contact,
  );
  protected readonly phone = computed(() =>
    readablePhone(this.contact()?.establishment_phone ?? ''),
  );

  /** Liens simples : aucun script d'un réseau social n'est chargé. */
  protected readonly links = computed(() => {
    const content = this.release()!.content;
    const place = `${content.establishment_name}, ${content.establishment_city}`;
    return {
      whatsapp: `https://wa.me/?text=${encodeURIComponent(`${content.title}\n${place}\n${this.url()}`)}`,
      facebook: `https://www.facebook.com/sharer/sharer.php?u=${encodeURIComponent(this.url())}`,
      map: `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(place)}`,
    };
  });

  constructor() {
    inject(ActivatedRoute)
      .paramMap.pipe(takeUntilDestroyed())
      .subscribe((params) => {
        this.code.set(params.get('code')!);
        this.loading.reset();
        void this.load();
      });
    inject(DestroyRef).onDestroy(() => this.tags.clear());
  }

  protected async load(): Promise<void> {
    const code = this.code();
    this.isUnknown.set(false);
    await this.loading.run(async () => {
      try {
        const page = await this.api.get(code);
        this.describe(page);
        if (page.release) {
          this.counter.view(code);
        }

        return page;
      } catch (error) {
        if (ApiError.from(error).code === 'release.not_found') {
          this.isUnknown.set(true);
          this.tags.hide('Avis introuvable — FamilyAlert');
        }

        throw error;
      }
    });
  }

  protected async share(): Promise<void> {
    try {
      await navigator.share({ title: this.release()!.content.title, url: this.url() });
      this.count('other_share');
    } catch {
      // La personne a fermé la fenêtre de partage.
    }
  }

  protected async copy(): Promise<void> {
    await navigator.clipboard.writeText(this.url());
    this.toast.show('Lien copié.');
    this.count('link_copy');
  }

  protected count(kind: CountKind): void {
    this.counter.add(this.code(), kind);
  }

  private describe({ release }: ReleasePageData): void {
    if (!release) {
      this.tags.hide("Cet avis n'est plus en cours — FamilyAlert");
      return;
    }

    const { title, body, establishment_name } = release.content;
    this.tags.describe(
      `${title} — ${establishment_name}`,
      body.replace(/\s+/g, ' ').slice(0, DESCRIPTION_LENGTH),
      this.url(),
    );
  }
}
