import { ActivationDto } from '../../shared/components/activation-link';
import { EstablishmentStatus, EstablishmentType, Region } from '../../shared/establishment-labels';
import { Tone } from '../../shared/tone';

export interface EstablishmentListItemDto {
  id: string;
  name: string;
  type: EstablishmentType;
  region: Region;
  city: string;
  status: EstablishmentStatus;
  created_at: string;
}

export interface EstablishmentDetailDto extends EstablishmentListItemDto {
  address: string | null;
  phone: string;
  email: string;
  decision_reason: string | null;
  decided_at: string | null;
  applicant_name: string | null;
  applicant_phone: string | null;
  applicant_email: string | null;
  version: number;
}

/** Établissement ajouté par le superadmin, déjà actif. */
export interface CreatedEstablishmentDto {
  id: string;
  activation: ActivationDto;
}

export const STATUS_LABELS: Record<EstablishmentStatus, string> = {
  pending: 'À examiner',
  active: 'Actif',
  suspended: 'Suspendu',
  rejected: 'Refusé',
};

export const STATUS_TONES: Record<EstablishmentStatus, Tone> = {
  pending: 'amber',
  active: 'teal',
  suspended: 'coral',
  rejected: 'neutral',
};
