import { computed, inject, Injectable } from '@angular/core';
import { Task } from '../../core/api/task';
import { CasesApi } from './cases-api';
import { ToDo } from './cases';

/** Ce qui attend la personne connectée : liste de l'accueil et compteur du menu. */
@Injectable({ providedIn: 'root' })
export class ToDoService {
  private readonly api = inject(CasesApi);

  readonly loading = new Task<ToDo>();
  readonly count = computed(() => {
    const toDo = this.loading.value();
    return toDo ? toDo.to_approve.total + toDo.to_correct.total + toDo.to_publish.total : 0;
  });

  /** À appeler après chaque action qui change l'état d'un avis. */
  refresh(): Promise<boolean> {
    return this.loading.run(() => this.api.toDo());
  }
}
