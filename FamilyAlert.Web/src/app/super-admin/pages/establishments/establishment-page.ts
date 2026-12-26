import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Task } from '../../../core/api/task';
import { ActivationDto } from '../../../shared/components/activation-link';
import {
  ESTABLISHMENT_TYPES,
  EstablishmentType,
  optionsOf,
  REGIONS,
} from '../../../shared/establishment-labels';
import { readyToSend } from '../../../shared/forms';
import { EstablishmentsApi } from '../../data-access/establishments-api';
import { EstablishmentDetailDto, STATUS_LABELS, STATUS_TONES } from '../../data-access/models';

type Action = 'approve' | 'reject' | 'suspend' | 'reactivate' | 'identity';

@Component({
  selector: 'fa-establishment-page',
  standalone: false,
  templateUrl: './establishment-page.html',
  styleUrl: './establishment-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstablishmentPage {
  private readonly api = inject(EstablishmentsApi);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  private readonly forms = inject(NonNullableFormBuilder);

  protected readonly statuses = STATUS_LABELS;
  protected readonly tones = STATUS_TONES;
  protected readonly regions = REGIONS;
  protected readonly types = ESTABLISHMENT_TYPES;
  protected readonly typeOptions = optionsOf(ESTABLISHMENT_TYPES);
  protected readonly loading = new Task<EstablishmentDetailDto>();
  protected readonly acting = new Task();
  protected readonly action = signal<Action | null>(null);
  protected readonly isVerified = signal(false);
  protected readonly activation = signal<ActivationDto | null>(null);
  protected readonly outcome = signal<string | null>(null);
  protected readonly reasonForm = this.forms.group({
    reason: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(500)]],
  });
  protected readonly identityForm = this.forms.group({
    name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(150)]],
    type: ['public_hospital' as EstablishmentType],
  });

  constructor() {
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.get(this.id));
  }

  protected open(action: Action | null): void {
    this.acting.reset();
    this.isVerified.set(false);
    this.outcome.set(null);
    this.reasonForm.reset();
    if (action === 'identity') {
      const { name, type } = this.loading.value()!;
      this.identityForm.reset({ name, type });
    }

    this.action.set(action);
  }

  protected approve(): Promise<void> {
    return this.act(async () => {
      this.activation.set(await this.api.approve(this.id));
      return "L'établissement est actif.";
    });
  }

  protected reject(): Promise<void> {
    return this.actWithReason(async (reason) => {
      const { email_sent } = await this.api.reject(this.id, reason);
      return email_sent
        ? 'La demande est refusée et le demandeur a été prévenu par e-mail.'
        : "La demande est refusée, mais l'e-mail n'a pas pu être envoyé et les coordonnées du demandeur sont effacées.";
    });
  }

  protected suspend(): Promise<void> {
    return this.actWithReason(async (reason) => {
      await this.api.suspend(this.id, reason);
      this.activation.set(null);
      return "L'établissement est suspendu. Ses utilisateurs sont déconnectés.";
    });
  }

  protected reactivate(): Promise<void> {
    return this.act(async () => {
      await this.api.reactivate(this.id);
      return "L'établissement est de nouveau actif.";
    });
  }

  protected async saveIdentity(event: Event): Promise<void> {
    if (readyToSend(this.identityForm, event)) {
      const { name, type } = this.identityForm.getRawValue();
      await this.act(async () => {
        await this.api.updateIdentity(this.id, name, type, this.loading.value()!.version);
        return 'Nom et type enregistrés.';
      });
    }
  }

  private async actWithReason(work: (reason: string) => Promise<string>): Promise<void> {
    if (readyToSend(this.reasonForm)) {
      await this.act(() => work(this.reasonForm.getRawValue().reason));
    }
  }

  private async act(work: () => Promise<string>): Promise<void> {
    let outcome = '';
    const isDone = await this.acting.run(async () => {
      outcome = await work();
    });
    if (isDone) {
      this.open(null);
      this.outcome.set(outcome);
      await this.load();
    }
  }
}
