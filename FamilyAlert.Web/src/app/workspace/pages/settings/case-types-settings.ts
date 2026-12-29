import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Task } from '../../../core/api/task';
import { ToastService } from '../../../shared/toast-service';
import { CaseTypeListDto, FAMILY_LABELS, FAMILY_TONES } from '../../data-access/case-types';
import { CaseTypesApi } from '../../data-access/case-types-api';

@Component({
  selector: 'fa-case-types-settings',
  standalone: false,
  templateUrl: './case-types-settings.html',
  styleUrl: './case-types-settings.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseTypesSettings {
  private readonly api = inject(CaseTypesApi);
  private readonly toast = inject(ToastService);

  protected readonly tones = FAMILY_TONES;
  protected readonly loading = new Task<CaseTypeListDto>();
  protected readonly adding = new Task();
  protected readonly families = computed(() => {
    const types = this.loading.value()?.case_types ?? [];
    return (['living', 'deceased'] as const)
      .map((family) => ({
        family,
        label: FAMILY_LABELS[family],
        types: types.filter((t) => t.family === family),
      }))
      .filter((group) => group.types.length > 0);
  });
  protected readonly hasNoneActive = computed(() => {
    const types = this.loading.value()?.case_types;
    return !!types?.length && types.every((t) => !t.is_active);
  });

  constructor() {
    void this.load();
  }

  protected load(): Promise<boolean> {
    return this.loading.run(() => this.api.list());
  }

  protected async addMissing(): Promise<void> {
    if (await this.adding.run(() => this.api.addMissing())) {
      this.toast.show('Types de cas ajoutés.');
      await this.load();
    }
  }
}
