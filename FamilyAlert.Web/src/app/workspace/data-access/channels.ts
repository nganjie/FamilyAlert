import { NoticeContent, readablePhone } from '../../shared/components/notice';
import { Tone } from '../../shared/tone';

export type Channel = 'poster' | 'whatsapp' | 'media';
export type DeliveryState = 'pending' | 'done' | 'failed' | 'cancelled';

/** Un avis diffusé hors du site. */
export interface ChannelPublication {
  id: string;
  version_number: number;
  channel: Channel;
  /** Vide pour l'affiche et WhatsApp. */
  media_name: string | null;
  state: DeliveryState;
  at: string;
  by: string | null;
  removal: DeliveryState | null;
  removed_at: string | null;
  /** L'avis n'est plus en cours, mais circule peut-être encore ici. */
  is_to_remove: boolean;
  is_failed: boolean;
}

export interface MediaChoice {
  id: string;
  name: string;
  /** A déjà reçu l'avis en ligne, ou va le recevoir. */
  is_served: boolean;
}

export interface Audience {
  views: number;
  shares: number;
}

export interface CaseChannels {
  /** De la plus récente à la plus ancienne. */
  publications: ChannelPublication[];
  /** Vide pour qui ne peut pas publier. */
  media: MediaChoice[];
  /** Page publique, depuis la première publication. */
  audience: Audience;
}

export interface MediaContact {
  id: string;
  name: string;
  email: string;
  version: number;
}

export interface MediaSettingsDto {
  message: string | null;
  contacts: MediaContact[];
}

export const PLACE_LABELS: Record<Exclude<Channel, 'media'>, string> = {
  poster: 'Affiche',
  whatsapp: 'WhatsApp',
};

export const DELIVERY_LABELS: Record<DeliveryState, string> = {
  pending: 'Envoi en cours',
  done: 'Envoyé',
  failed: 'Non envoyé',
  cancelled: 'Annulé',
};

export const DELIVERY_TONES: Record<DeliveryState, Tone> = {
  pending: 'amber',
  done: 'teal',
  failed: 'coral',
  cancelled: 'neutral',
};

/** Où l'avis a été diffusé : « Affiche », « WhatsApp » ou le nom du média. */
export function placeOf({ channel, media_name }: ChannelPublication): string {
  return channel === 'media' ? media_name! : PLACE_LABELS[channel];
}

/** L'avis mot pour mot, avec le contact et le lien. */
export function whatsappUrl(content: NoticeContent, url: string): string {
  const text = [
    `*${content.title}*`,
    content.body,
    `${content.establishment_name}, ${content.establishment_city}\nTéléphone : ${readablePhone(content.establishment_phone)}\nRéférence : ${content.reference}`,
    url,
  ].join('\n\n');
  return `https://wa.me/?text=${encodeURIComponent(text)}`;
}
