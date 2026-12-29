import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { stubDialog } from '../../../testing/dialog';
import { SharedModule } from '../shared-module';

@Component({
  imports: [SharedModule],
  template: `<button id="opener" type="button">Ouvrir</button>
    @if (isOpen()) {
      <fa-confirm
        question="Désactiver ce compte ?"
        action="Désactiver"
        isDanger
        [isBusy]="isBusy()"
        (confirmed)="confirmed()"
        (cancelled)="cancelled()"
      />
    }`,
})
class Host {
  readonly isOpen = signal(false);
  readonly isBusy = signal(false);
  confirmed = vi.fn(() => this.isBusy.set(true));
  cancelled = vi.fn(() => this.isOpen.set(false));
}

describe('Confirm', () => {
  let fixture: ComponentFixture<Host>;
  let page: HTMLElement;
  const dialog = () => page.querySelector('dialog')!;
  const button = (label: string) =>
    [...page.querySelectorAll('button')].find((b) => b.textContent.trim() === label)!;
  const escape = async () => {
    const event = new Event('cancel', { cancelable: true });
    dialog().dispatchEvent(event);
    await fixture.whenStable();
    return event;
  };

  beforeEach(async () => {
    stubDialog();
    fixture = TestBed.createComponent(Host);
    page = fixture.nativeElement as HTMLElement;
    document.body.append(page);
    await fixture.whenStable();
    button('Ouvrir').focus();
    fixture.componentInstance.isOpen.set(true);
    await fixture.whenStable();
  });

  it('ouvre une fenêtre nommée par sa question, avec le focus dessus', () => {
    expect(dialog().open).toBe(true);
    const label = page.querySelector(`#${dialog().getAttribute('aria-labelledby')}`)!;
    expect(label.textContent).toContain('Désactiver ce compte ?');
    expect(document.activeElement).toBe(label);
  });

  it("n'envoie qu'une fois malgré un double clic", async () => {
    button('Désactiver').click();
    await fixture.whenStable();
    button('Désactiver').click();
    expect(fixture.componentInstance.confirmed).toHaveBeenCalledTimes(1);
    expect(button('Désactiver').getAttribute('aria-busy')).toBe('true');
  });

  it("rend le focus au bouton d'origine après Annuler ou Échap", async () => {
    button('Annuler').click();
    await fixture.whenStable();
    expect(document.activeElement?.id).toBe('opener');

    fixture.componentInstance.isOpen.set(true);
    await fixture.whenStable();
    await escape();
    expect(fixture.componentInstance.cancelled).toHaveBeenCalledTimes(2);
    expect(document.activeElement?.id).toBe('opener');
  });

  it("ignore Échap pendant l'envoi", async () => {
    fixture.componentInstance.isBusy.set(true);
    await fixture.whenStable();
    expect((await escape()).defaultPrevented).toBe(true);
    expect(fixture.componentInstance.cancelled).not.toHaveBeenCalled();
  });
});
