import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { ActivationDto } from '../../../shared/components/activation-link';
import { Page } from '../../../shared/page';
import { ToastService } from '../../../shared/toast-service';
import { Tone } from '../../../shared/tone';
import { AdminApi } from '../../data-access/admin-api';
import { RoleDto, UserListItemDto, UserState } from '../../data-access/models';

const STATES: Record<UserState, string> = {
  invited: 'Invitation envoyée',
  active: 'Actif',
  disabled: 'Désactivé',
};

const TONES: Record<UserState, Tone> = { invited: 'amber', active: 'teal', disabled: 'neutral' };

@Component({
  selector: 'fa-users-settings',
  standalone: false,
  templateUrl: './users-settings.html',
  styleUrl: './users-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersSettings {
  private readonly api = inject(AdminApi);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);

  protected readonly states = STATES;
  protected readonly tones = TONES;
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
    if (activation === null) {
      this.toast.show('Modifications enregistrées.');
    }

    if (wasMe) {
      // Ses propres droits ont pu changer : le menu doit suivre.
      await this.auth.reloadMe();
    }

    await this.load();
  }

  protected async setDisabled(user: UserListItemDto, isDisabled: boolean): Promise<void> {
    if (await this.acting.run(() => this.api.setDisabled(user.id, isDisabled))) {
      this.disabling.set(null);
      this.toast.show(`Compte de ${user.name} ${isDisabled ? 'désactivé' : 'réactivé'}.`);
      await this.load();
    }
  }

  protected renewLink(id: string): Promise<boolean> {
    this.edit(null);
    return this.acting.run(async () => this.activation.set(await this.api.renewLink(id)));
  }
}
