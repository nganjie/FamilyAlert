import { inject, Injectable } from '@angular/core';
import { ApiClient, QueryValues } from '../../core/api/api-client';
import { NoticeContent } from '../../shared/components/notice';
import { Region } from '../../shared/establishment-labels';
import { Page } from '../../shared/page';
import { Tone } from '../../shared/tone';

/** Situation d'une personne recherchée. */
export type Situation = 'living' | 'deceased';

export interface ReleaseListItem {
  code: string;
  title: string;
  excerpt: string;
  reference: string;
  establishment_name: string;
  establishment_city: string;
  region: Region;
  family: Situation;
  published_at: string;
}

export interface PublicRelease {
  content: NoticeContent;
  family: Situation;
  published_at: string;
}

export interface PublicContact {
  establishment_name: string;
  establishment_city: string;
  establishment_phone: string;
}

export interface ReleasePageData {
  /** Vide si l'avis n'est plus en cours. */
  release: PublicRelease | null;
  /** Contact d'un avis fermé ; vide si l'établissement n'est plus joignable par le site. */
  contact: PublicContact | null;
}

export interface PublicFeedback {
  relationship: string;
  message: string;
  name: string;
  phone: string;
  consent: boolean;
  /** Champ piège. */
  website: string;
}

export interface PublicEstablishment {
  id: string;
  name: string;
  city: string;
}

/** Ce qui est compté sur la page d'un avis. */
export type CountKind = 'view' | 'whatsapp_share' | 'facebook_share' | 'link_copy' | 'other_share';

/** Un décès garde une couleur neutre. */
export const SITUATION_TONES: Record<Situation, Tone> = { living: 'teal', deceased: 'neutral' };

/** Lien du visiteur avec la personne. */
export const RELATIONSHIPS = [
  { value: 'family', label: 'De la famille' },
  { value: 'friend', label: 'Un ami ou une amie' },
  { value: 'neighbour', label: 'Un voisin ou une voisine' },
  { value: 'colleague', label: 'Un ou une collègue' },
  { value: 'other', label: 'Autre' },
];

/** Routes `/api/public/releases`, lisibles sans compte. */
@Injectable({ providedIn: 'root' })
export class ReleasesApi {
  private readonly api = inject(ApiClient);

  search(criteria: QueryValues): Promise<Page<ReleaseListItem>> {
    return this.api.get('/public/releases', criteria);
  }

  establishments(): Promise<PublicEstablishment[]> {
    return this.api.get('/public/releases/establishments');
  }

  get(code: string): Promise<ReleasePageData> {
    return this.api.get(`/public/releases/${encodeURIComponent(code)}`);
  }

  count(code: string, kind: CountKind): Promise<void> {
    return this.api.post(`/public/releases/${encodeURIComponent(code)}/count`, { kind });
  }

  /** « J'ai une information ». */
  inform(code: string, body: PublicFeedback): Promise<void> {
    return this.api.post(`/public/releases/${encodeURIComponent(code)}/feedback`, body);
  }
}
