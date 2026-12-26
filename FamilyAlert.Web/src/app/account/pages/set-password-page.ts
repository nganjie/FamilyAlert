import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiClient } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api-error';
import { Task } from '../../core/api/task';
import { NEW_PASSWORD, readyToSend } from '../../shared/forms';

/** Choix du mot de passe depuis un lien reçu : activation d'un compte, ou mot de passe oublié. */
@Component({
  selector: 'fa-set-password-page',
  standalone: false,
  template: `
    <div class="page">
      <h1>{{ isActivation ? 'Activer votre compte' : 'Nouveau mot de passe' }}</h1>
      @if (isDone()) {
        <div class="message" data-tone="teal" role="status">
          <svg faIcon="circle-check"></svg>
          <p>Votre mot de passe est enregistré.</p>
        </div>
        <a class="btn btn-block" routerLink="/connexion">Se connecter</a>
      } @else if (isLinkInvalid()) {
        <fa-error text="Ce lien a expiré, a déjà servi, ou est incomplet." />
        @if (isActivation) {
          <p>Demandez un nouveau lien à votre administrateur, ou recevez-en un vous-même :</p>
        }
        <a class="btn btn-block" routerLink="/mot-de-passe-oublie">Recevoir un nouveau lien</a>
      } @else {
        <form class="stack" [formGroup]="form" (ngSubmit)="submit($event)" novalidate>
          <fa-password-input
            inputId="new-password"
            label="Choisissez votre mot de passe"
            hint="Au moins 10 caractères. Une phrase est plus sûre et plus facile à retenir."
            [control]="form.controls.password"
          />
          @if (sending.error(); as message) {
            <fa-error [text]="message" />
          }
          <button
            type="submit"
            class="btn btn-block"
            [disabled]="sending.running()"
            [attr.aria-busy]="sending.running()"
          >
            Enregistrer
          </button>
        </form>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SetPasswordPage {
  private readonly api = inject(ApiClient);
  private readonly route = inject(ActivatedRoute).snapshot;
  private readonly token = this.route.fragment ?? '';

  protected readonly isActivation = this.route.data['isActivation'] === true;
  protected readonly form = inject(NonNullableFormBuilder).group({ password: ['', NEW_PASSWORD] });
  protected readonly sending = new Task();
  protected readonly isDone = signal(false);
  protected readonly isLinkInvalid = signal(!/^[0-9a-f]{64}$/.test(this.token));

  constructor() {
    // Le lien vaut un mot de passe : il ne reste ni à l'écran ni dans l'historique.
    const location = inject(Location);
    location.replaceState(location.path(false));
  }

  protected async submit(event: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const body = { token: this.token, password: this.form.getRawValue().password };
    const path = this.isActivation ? '/auth/activate' : '/auth/reset-password';
    const isSaved = await this.sending.run(async () => {
      try {
        await this.api.post(path, body);
      } catch (error) {
        this.isLinkInvalid.set(error instanceof ApiError && error.code === 'account.link_invalid');
        throw error;
      }
    });
    this.isDone.set(isSaved);
  }
}
