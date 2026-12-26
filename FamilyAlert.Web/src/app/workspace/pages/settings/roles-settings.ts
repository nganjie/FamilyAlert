import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { Permission } from '../../../core/auth/models';
import { optionsOf } from '../../../shared/establishment-labels';
import { readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import { AdminApi } from '../../data-access/admin-api';
import { RoleDto } from '../../data-access/models';
import { PERMISSION_LABELS } from '../../data-access/permission-labels';

@Component({
  selector: 'fa-roles-settings',
  standalone: false,
  templateUrl: './roles-settings.html',
  styleUrl: './roles-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RolesSettings {
  private readonly api = inject(AdminApi);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);

  protected readonly labels = PERMISSION_LABELS;
  protected readonly permissions = optionsOf(PERMISSION_LABELS);
  protected readonly loading = new Task<RoleDto[]>();
  protected readonly saving = new Task();
  /** Rôle modifié, ou `new` pour un ajout. */
  protected readonly editing = signal<RoleDto | 'new' | null>(null);
  protected readonly chosen = signal<ReadonlySet<Permission>>(new Set());
  protected readonly hasNoPermission = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(60)]],
    isActive: [true],
  });

  constructor() {
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.roles());
  }

  protected edit(role: RoleDto | 'new' | null): void {
    const current = role === 'new' ? null : role;
    this.saving.reset();
    this.hasNoPermission.set(false);
    this.form.reset({ name: current?.name ?? '', isActive: current?.is_active ?? true });
    this.chosen.set(new Set(current?.permissions));
    this.editing.set(role);
  }

  /** Agir sur un dossier suppose de pouvoir le voir : le serveur l'ajoute, l'écran le montre. */
  protected toggle(permission: Permission, isChosen: boolean): void {
    const next = new Set(this.chosen());
    if (isChosen) {
      next.add(permission);
    } else {
      next.delete(permission);
    }

    if ([...next].some((p) => p !== 'administer')) {
      next.add('read_cases');
    }

    this.chosen.set(next);
  }

  /** « Voir les dossiers » ne peut pas être retirée seule. */
  protected isImplied(permission: Permission): boolean {
    return (
      permission === 'read_cases' &&
      [...this.chosen()].some((p) => p !== 'administer' && p !== 'read_cases')
    );
  }

  protected async submit(event: Event): Promise<void> {
    this.hasNoPermission.set(this.chosen().size === 0);
    if (!readyToSend(this.form, event) || this.hasNoPermission()) {
      return;
    }

    const role = this.editing()!;
    const { name, isActive } = this.form.getRawValue();
    const permissions = [...this.chosen()];
    const isSaved = await this.saving.run(async () => {
      if (role === 'new') {
        await this.api.createRole(name, permissions);
      } else {
        await this.api.updateRole({ ...role, name, permissions, is_active: isActive });
        await this.auth.reloadMe();
      }
    });
    if (isSaved) {
      this.toast.show('Rôle enregistré.');
      this.edit(null);
      await this.load();
    }
  }
}
