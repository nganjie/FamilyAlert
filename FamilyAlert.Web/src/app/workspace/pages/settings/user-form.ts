import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  OnInit,
  output,
} from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { ActivationDto } from '../../../shared/components/activation-link';
import { EMAIL, NAME, PHONE, readyToSend } from '../../../shared/forms';
import { AdminApi } from '../../data-access/admin-api';
import { RoleDto, UserListItemDto } from '../../data-access/models';

/** Ajout ou modification d'un utilisateur. */
@Component({
  selector: 'fa-user-form',
  standalone: false,
  template: `
    <form class="inset" [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
      <h3>{{ user() ? 'Modifier ' + user()!.name : 'Ajouter un utilisateur' }}</h3>
      <div class="fields is-double">
        <fa-field for="user-name" label="Nom et prénom" [control]="form.controls.name">
          <input id="user-name" formControlName="name" autocomplete="off" />
        </fa-field>
        <fa-field for="user-phone" label="Téléphone" [control]="form.controls.phone">
          <input id="user-phone" type="tel" formControlName="phone" autocomplete="off" />
        </fa-field>
        <fa-field
          for="user-email"
          label="Adresse e-mail"
          class="is-wide"
          [hint]="emailHint()"
          [control]="form.controls.email"
        >
          <input
            id="user-email"
            type="email"
            formControlName="email"
            autocomplete="off"
            [readOnly]="isEmailLocked()"
          />
        </fa-field>
      </div>
      <fieldset aria-labelledby="user-roles">
        <h4 id="user-roles">Rôles</h4>
        <div class="fields is-double choices">
          @for (role of choices(); track role.id) {
            <label class="choice choice-card">
              <input
                type="checkbox"
                [checked]="selected.has(role.id)"
                (change)="toggle(role.id, $any($event.target).checked)"
              />
              <span>{{ role.name }}{{ role.is_active ? '' : ' (désactivé)' }}</span>
            </label>
          }
        </div>
      </fieldset>
      @if (saving.error(); as message) {
        <fa-error [text]="message" />
      }
      <div class="actions">
        <button
          type="submit"
          class="btn"
          [disabled]="saving.running()"
          [attr.aria-busy]="saving.running()"
        >
          {{ user() ? 'Enregistrer' : 'Créer le compte' }}
        </button>
        <button type="button" class="btn btn-secondary" (click)="cancelled.emit()">Annuler</button>
      </div>
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserForm implements OnInit {
  private readonly api = inject(AdminApi);

  readonly user = input<UserListItemDto | null>(null);
  readonly roles = input.required<RoleDto[]>();
  /** Porte le lien d'activation s'il vient d'être créé. */
  readonly saved = output<ActivationDto | null>();
  readonly cancelled = output();

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', NAME],
    phone: ['', PHONE],
    email: ['', EMAIL],
  });
  protected readonly selected = new Set<string>();
  protected readonly saving = new Task<ActivationDto | null>();
  protected readonly isEmailLocked = computed(
    () => (this.user() ?? { state: 'invited' }).state !== 'invited',
  );
  protected readonly emailHint = computed(() =>
    this.isEmailLocked()
      ? 'Elle ne change plus une fois le compte activé.'
      : 'Un lien pour activer le compte y sera envoyé.',
  );

  /** Un rôle désactivé n'apparaît que chez une personne qui l'a déjà. */
  protected readonly choices = computed(() => {
    const held = this.user()?.roles.map((r) => r.id) ?? [];
    return this.roles().filter((r) => r.is_active || held.includes(r.id));
  });

  ngOnInit(): void {
    const user = this.user();
    if (user !== null) {
      this.form.reset(user);
      user.roles.forEach((r) => this.selected.add(r.id));
    }
  }

  protected toggle(id: string, isChosen: boolean): void {
    if (isChosen) {
      this.selected.add(id);
    } else {
      this.selected.delete(id);
    }
  }

  protected async submit(event: Event): Promise<void> {
    if (readyToSend(this.form, event) && (await this.saving.run(() => this.save()))) {
      this.saved.emit(this.saving.value());
    }
  }

  private async save(): Promise<ActivationDto | null> {
    const contacts = this.form.getRawValue();
    const user = this.user();
    const roleIds = [...this.selected];
    if (user === null) {
      return this.api.createUser(contacts, roleIds);
    }

    // Les droits d'abord : s'ils sont refusés, rien d'autre n'a changé.
    if (roleIds.length !== user.roles.length || user.roles.some((r) => !this.selected.has(r.id))) {
      await this.api.setRoles(user.id, roleIds);
    }

    return this.api.updateUser(user.id, contacts);
  }
}
