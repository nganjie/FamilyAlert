import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { Permission } from '../../core/auth/models';
import { ActivationDto } from '../../shared/components/activation-link';
import { Page } from '../../shared/page';
import {
  EstablishmentContacts,
  EstablishmentProfileDto,
  RoleDto,
  UserContacts,
  UserFilter,
  UserListItemDto,
} from './models';

/** Routes `/api/admin/*`, réservées à qui administre l'établissement. */
@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly api = inject(ApiClient);

  establishment(): Promise<EstablishmentProfileDto> {
    return this.api.get('/admin/establishment');
  }

  updateEstablishment(contacts: EstablishmentContacts, version: number): Promise<void> {
    return this.api.put('/admin/establishment', { ...contacts, version });
  }

  users(filter: UserFilter): Promise<Page<UserListItemDto>> {
    return this.api.get('/admin/users', { ...filter });
  }

  createUser(contacts: UserContacts, roleIds: string[]): Promise<ActivationDto> {
    return this.api.post('/admin/users', { ...contacts, role_ids: roleIds });
  }

  /** Renvoie un nouveau lien si l'adresse d'un compte pas encore activé a changé. */
  updateUser(id: string, contacts: UserContacts): Promise<ActivationDto | null> {
    return this.api.put(`/admin/users/${id}`, contacts);
  }

  setRoles(id: string, roleIds: string[]): Promise<void> {
    return this.api.put(`/admin/users/${id}/roles`, { role_ids: roleIds });
  }

  setDisabled(id: string, isDisabled: boolean): Promise<void> {
    return this.api.put(`/admin/users/${id}/disabled`, { is_disabled: isDisabled });
  }

  renewLink(id: string): Promise<ActivationDto> {
    return this.api.post(`/admin/users/${id}/activation-link`);
  }

  roles(): Promise<RoleDto[]> {
    return this.api.get('/admin/roles');
  }

  createRole(name: string, permissions: Permission[]): Promise<string> {
    return this.api.post('/admin/roles', { name, permissions });
  }

  updateRole(role: RoleDto): Promise<void> {
    const { name, permissions, is_active, version } = role;
    return this.api.put(`/admin/roles/${role.id}`, { name, permissions, is_active, version });
  }
}
