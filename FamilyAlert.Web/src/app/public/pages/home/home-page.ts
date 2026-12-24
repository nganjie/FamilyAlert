import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HealthService } from '../../data-access/health-service';

type ServiceState = 'checking' | 'available' | 'unavailable';

/** Page provisoire : vérifie que le site et l'API communiquent. Remplacée par le portail (espace-public). */
@Component({
  selector: 'fa-public-home-page',
  standalone: false,
  templateUrl: './home-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicHomePage {
  private readonly health = inject(HealthService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly state = signal<ServiceState>('checking');

  constructor() {
    this.check();
  }

  protected check(): void {
    this.state.set('checking');
    this.health
      .check()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.state.set('available'),
        error: () => this.state.set('unavailable'),
      });
  }
}
