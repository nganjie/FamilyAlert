import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Task } from '../../core/api/task';
import { SharedModule } from '../shared-module';
import { TOAST_MS, ToastService } from '../toast-service';
import { initialsOf } from './initials';

@Component({
  imports: [SharedModule],
  template: `<fa-page-state [task]="task" (retry)="retry()" /><fa-toast />`,
})
class Host {
  readonly task = new Task<string>();
  retry = vi.fn();
}

describe('États de page et annonces', () => {
  it("montre le chargement, puis l'erreur avec « Réessayer », puis rien", async () => {
    const fixture = TestBed.createComponent(Host);
    const page = fixture.nativeElement as HTMLElement;
    const { task, retry } = fixture.componentInstance;
    let fail!: (error: Error) => void;
    const failing = task.run(() => new Promise((_, reject) => (fail = reject)));
    await fixture.whenStable();
    expect(page.textContent).toContain('Chargement…');

    fail(new Error());
    await failing;
    await fixture.whenStable();
    expect(page.querySelector('[role=alert]')).not.toBeNull();
    page.querySelector<HTMLButtonElement>('button')!.click();
    expect(retry).toHaveBeenCalledOnce();

    await task.run(() => Promise.resolve('ok'));
    await fixture.whenStable();
    expect(page.querySelector('fa-page-state')!.textContent.trim()).toBe('');
  });

  it("annonce un message dans une zone déjà présente, puis l'efface", async () => {
    vi.useFakeTimers();
    try {
      const fixture = TestBed.createComponent(Host);
      const zone = () =>
        (fixture.nativeElement as HTMLElement).querySelector('fa-toast [role=status]')!;
      fixture.detectChanges();
      expect(zone().textContent.trim()).toBe('');

      const toast = TestBed.inject(ToastService);
      toast.show('Premier');
      vi.advanceTimersByTime(TOAST_MS - 1);
      toast.show('Enregistré.');
      vi.advanceTimersByTime(TOAST_MS - 1);
      fixture.detectChanges();
      expect(zone().textContent.trim()).toBe('Enregistré.');

      vi.advanceTimersByTime(1);
      fixture.detectChanges();
      expect(zone().textContent.trim()).toBe('');
    } finally {
      vi.useRealTimers();
    }
  });

  it.each([
    ['Awa Fictif', 'AF'],
    ['awa marie de fictif', 'AF'],
    ['Élodie', 'ÉL'],
    ['  ', '?'],
  ])('réduit « %s » à %s', (name, expected) => expect(initialsOf(name)).toBe(expected));
});
