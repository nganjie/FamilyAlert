import { inject, Injectable } from '@angular/core';
import { ApiClient, QueryValues } from '../../core/api/api-client';
import { JournalPage } from './journal';

/** Route `/api/admin/journal`. */
@Injectable({ providedIn: 'root' })
export class JournalApi {
  private readonly api = inject(ApiClient);

  /** `before` : dernière ligne déjà lue. */
  search(criteria: QueryValues): Promise<JournalPage> {
    return this.api.get('/admin/journal', criteria);
  }
}
