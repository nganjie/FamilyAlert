import { inject, Injectable } from '@angular/core';
import { ApiClient } from '../../core/api/api-client';
import { CaseChannels, Channel, MediaSettingsDto } from './channels';

/** Routes `/api/cases/{id}/publications` et contacts des médias. */
@Injectable({ providedIn: 'root' })
export class ChannelsApi {
  private readonly api = inject(ApiClient);

  get(caseId: string): Promise<CaseChannels> {
    return this.api.get(`/cases/${caseId}/publications`);
  }

  poster(caseId: string): Promise<Blob> {
    return this.api.download(`/cases/${caseId}/poster`);
  }

  confirm(caseId: string, channel: Exclude<Channel, 'media'>): Promise<CaseChannels> {
    return this.api.post(`/cases/${caseId}/publications`, { channel });
  }

  sendToMedia(caseId: string, contactIds: string[]): Promise<CaseChannels> {
    return this.api.post(`/cases/${caseId}/publications/media`, { contact_ids: contactIds });
  }

  stopMedia(caseId: string): Promise<CaseChannels> {
    return this.api.post(`/cases/${caseId}/publications/media-stop`);
  }

  retry(caseId: string, publicationId: string): Promise<CaseChannels> {
    return this.api.post(`/cases/${caseId}/publications/${publicationId}/retry`);
  }

  /** Retiré à la main, ou échec ignoré. */
  remove(caseId: string, publicationId: string): Promise<CaseChannels> {
    return this.api.post(`/cases/${caseId}/publications/${publicationId}/remove`);
  }

  settings(): Promise<MediaSettingsDto> {
    return this.api.get('/admin/media-contacts');
  }

  addContact(contact: { name: string; email: string }): Promise<void> {
    return this.api.post('/admin/media-contacts', contact);
  }

  updateContact(
    id: string,
    contact: { name: string; email: string },
    version: number,
  ): Promise<void> {
    return this.api.put(`/admin/media-contacts/${id}`, { ...contact, version });
  }

  removeContact(id: string): Promise<void> {
    return this.api.delete(`/admin/media-contacts/${id}`);
  }

  saveMessage(message: string | null): Promise<void> {
    return this.api.put('/admin/media-contacts/message', { message });
  }
}
