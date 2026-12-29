import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Task } from '../../../core/api/task';
import { EMAIL, readyToSend } from '../../../shared/forms';
import { ToastService } from '../../../shared/toast-service';
import { MediaContact, MediaSettingsDto } from '../../data-access/channels';
import { ChannelsApi } from '../../data-access/channels-api';

/** Médias à qui l'établissement envoie ses avis, et phrase qui les accompagne. */
@Component({
  selector: 'fa-media-settings',
  standalone: false,
  templateUrl: './media-settings.html',
  styleUrl: './media-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MediaSettings {
  private readonly api = inject(ChannelsApi);
  private readonly toast = inject(ToastService);
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly loading = new Task<MediaSettingsDto>();
  protected readonly saving = new Task();
  protected readonly savingMessage = new Task();
  /** Contact modifié, ou `new` pour un ajout. */
  protected readonly editing = signal<MediaContact | 'new' | null>(null);
  protected readonly removing = signal<MediaContact | null>(null);
  protected readonly form = this.builder.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    email: ['', EMAIL],
  });
  protected readonly message = this.builder.control('', Validators.maxLength(500));

  constructor() {
    void this.start();
  }

  protected async start(): Promise<void> {
    if (await this.load()) {
      this.message.reset(this.loading.value()!.message ?? '');
    }
  }

  protected edit(contact: MediaContact | 'new' | null): void {
    this.saving.reset();
    this.removing.set(null);
    this.form.reset(contact && contact !== 'new' ? contact : {});
    this.editing.set(contact);
  }

  protected askRemove(contact: MediaContact): void {
    this.edit(null);
    this.removing.set(contact);
  }

  protected async submit(event: Event): Promise<void> {
    const contact = this.editing();
    if (!contact || !readyToSend(this.form, event)) {
      return;
    }

    const value = this.form.getRawValue();
    const isSaved = await this.saving.run(() =>
      contact === 'new'
        ? this.api.addContact(value)
        : this.api.updateContact(contact.id, value, contact.version),
    );
    await this.finish(isSaved, contact === 'new' ? 'Média ajouté.' : 'Média modifié.');
  }

  protected async remove(contact: MediaContact): Promise<void> {
    const isRemoved = await this.saving.run(() => this.api.removeContact(contact.id));
    await this.finish(isRemoved, 'Média supprimé.');
  }

  protected async saveMessage(): Promise<void> {
    const text = this.message.value.trim();
    if (await this.savingMessage.run(() => this.api.saveMessage(text || null))) {
      this.message.reset(text);
      this.toast.show('Message enregistré.');
    }
  }

  private load(): Promise<boolean> {
    return this.loading.run(() => this.api.settings());
  }

  private async finish(isDone: boolean, text: string): Promise<void> {
    if (isDone) {
      this.edit(null);
      this.toast.show(text);
      await this.load();
    }
  }
}
