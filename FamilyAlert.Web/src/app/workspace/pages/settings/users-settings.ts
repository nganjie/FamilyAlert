import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { ActivationDto } from '../../../shared/components/activation-link';
import { Page } from '../../../shared/page';
import { AdminApi } from '../../data-access/admin-api';
import { RoleDto, UserListItemDto, UserState } from '../../data-access/models';

const STATES: Record<UserState, string> = {
  invited: "N'a pas encore activé son compte",
  active: 'Actif',
  disabled: 'Désactivé',
};

@Component({
  selector: 'fa-users-settings',
  standalone: false,
  templateUrl: './users-settings.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersSettings {
  private readonly api = inject(AdminApi);
  private readonly auth = inject(AuthService);

  protected readonly states = STATES;
  protected readonly me = this.auth.me;
  protected readonly loading = new Task<{ users: Page<UserListItemDto>; roles: RoleDto[] }>();
  protected readonly acting = new Task();
  protected readonly filter = inject(NonNullableFormBuilder).group({
    q: [''],
    state: ['' as UserState | ''],
    role: [''],
  });
  /** Identifiant de la personne modifiée, ou `new` pour un ajout. */
  protected readonly editing = signal<string | null>(null);
  protected readonly disabling = signal<string | null>(null);
  protected readonly activation = signal<ActivationDto | null>(null);
  private offset = 0;

  constructor() {
    void this.load();
  }

  protected load(offset = this.offset): Promise<boolean> {
    this.offset = offset;
    const filter = { ...this.filter.getRawValue(), offset };
    return this.loading.run(async () => {
      const [users, roles] = await Promise.all([this.api.users(filter), this.api.roles()]);
      return { users, roles };
    });
  }

  protected edit(id: string | null): void {
    this.acting.reset();
    this.activation.set(null);
    this.disabling.set(null);
    this.editing.set(id);
  }

  protected askDisable(id: string): void {
    this.edit(null);
    this.disabling.set(id);
  }

  protected async onSaved(activation: ActivationDto | null): Promise<void> {
    const wasMe = this.editing() === this.me()?.id;
    this.edit(null);
    this.activation.set(activation);
    if (wasMe) {
      // Ses propres droits ont pu changer : le menu doit suivre.
      await this.auth.reloadMe();
    }

    await this.load();
  }

  protected async setDisabled(id: string, isDisabled: boolean): Promise<void> {
    if (await this.acting.run(() => this.api.setDisabled(id, isDisabled))) {
      this.disabling.set(null);
      await this.load();
    }
  }

  protected renewLink(id: string): Promise<boolean> {
    this.edit(null);
    return this.acting.run(async () => this.activation.set(await this.api.renewLink(id)));
  }
}
