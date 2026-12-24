import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { PHONE } from '../forms';
import { SharedModule } from '../shared-module';

@Component({
  imports: [SharedModule],
  template: `<fa-field for="phone" label="Téléphone" [control]="control">
    <input id="phone" [formControl]="control" />
  </fa-field>`,
})
class Host {
  readonly control = new FormControl('', { nonNullable: true, validators: PHONE });
}

describe('Field', () => {
  it("montre l'erreur après le passage dans le champ, puis l'efface", async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;
    const input = page.querySelector('input')!;
    const type = async (value: string) => {
      input.value = value;
      input.dispatchEvent(new Event('input'));
      await fixture.whenStable();
    };
    expect(page.querySelector('[role=alert]')).toBeNull();

    input.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
    expect(page.textContent).toContain('Ce champ est obligatoire.');

    await type('12');
    expect(page.textContent).toContain('numéro à 9 chiffres');
    await type('6 99 99 99 99');
    expect(page.querySelector('[role=alert]')).toBeNull();
  });
});
