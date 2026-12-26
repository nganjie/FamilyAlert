import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Ce que le public voit d'un avis. */
export interface NoticeContent {
  title: string;
  body: string;
  reference: string;
  establishment_name: string;
  establishment_city: string;
  establishment_phone: string;
}

/** Un numéro camerounais se lit par paires ; les autres restent tels quels. */
export function readablePhone(phone: string): string {
  const local = /^\+237(\d)(\d\d)(\d\d)(\d\d)(\d\d)$/.exec(phone);
  return local ? ['+237', ...local.slice(1)].join(' ') : phone;
}

/** L'avis, tel qu'il sera lu par les familles. */
@Component({
  selector: 'fa-notice',
  standalone: false,
  template: `
    <article>
      <header>
        <span class="icon-tile" data-tone="teal"><svg faIcon="hospital"></svg></span>
        <div>
          <strong>{{ content().establishment_name }}</strong>
          <small>{{ content().establishment_city }}</small>
        </div>
      </header>
      <h3>{{ content().title }}</h3>
      <p class="body">{{ content().body }}</p>
      <p class="phone">
        <svg faIcon="phone"></svg>
        <span
          ><small>Téléphone de l'établissement</small
          ><a [href]="'tel:' + content().establishment_phone">{{ phone() }}</a></span
        >
      </p>
      <small>Référence {{ content().reference }}</small>
    </article>
  `,
  styleUrl: './notice.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Notice {
  readonly content = input.required<NoticeContent>();
  protected readonly phone = computed(() => readablePhone(this.content().establishment_phone));
}
