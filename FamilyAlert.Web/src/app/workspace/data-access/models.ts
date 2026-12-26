import { Permission } from '../../core/auth/models';
import { EstablishmentType, Region } from '../../shared/establishment-labels';

export type UserState = 'invited' | 'active' | 'disabled';

export interface RoleRefDto {
  id: string;
  name: string;
  is_active: boolean;
}

export interface UserListItemDto {
  id: string;
  name: string;
  phone: string;
  email: string;
  state: UserState;
  last_sign_in_at: string | null;
  roles: RoleRefDto[];
}

export interface UserContacts {
  name: string;
  phone: string;
  email: string;
}

export interface UserFilter {
  q: string;
  state: UserState | '';
  role: string;
  offset: number;
}

export interface RoleDto {
  id: string;
  name: string;
  permissions: Permission[];
  is_active: boolean;
  user_count: number;
  version: number;
}

export interface EstablishmentContacts {
  region: Region;
  city: string;
  address: string | null;
  phone: string;
  email: string;
  allows_self_approval: boolean;
  /** Jours sans retour ni action avant de signaler un avis en ligne. */
  quiet_days: number;
}

export interface EstablishmentProfileDto extends EstablishmentContacts {
  id: string;
  name: string;
  type: EstablishmentType;
  version: number;
}
