import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { PHONE } from '../forms';
import { SharedModule } from '../shared-module';

@Component({
  imports: [SharedModule],
  template: `<fa-field
    for="phone"
    label="Téléphone"
    hint="Neuf chiffres."
    isOptional
    [control]="control"
  >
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
    const described = () =>
      (input.getAttribute('aria-describedby') ?? '')
        .split(' ')
        .map((id) => page.querySelector(`#${id}`)?.textContent.trim());
    expect(page.querySelector('[role=alert]')).toBeNull();
    expect(page.querySelector('label')!.textContent).toContain('Facultatif');
    expect(described()).toEqual(['Neuf chiffres.']);

    input.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
    expect(page.textContent).toContain('Ce champ est obligatoire.');

    expect(described()).toEqual(['Neuf chiffres.', 'Ce champ est obligatoire.']);
    expect(input.getAttribute('aria-invalid')).toBe('true');

    await type('12');
    expect(page.textContent).toContain('numéro à 9 chiffres');
    await type('6 99 99 99 99');
    expect(page.querySelector('[role=alert]')).toBeNull();
    expect(described()).toEqual(['Neuf chiffres.']);
    expect(input.hasAttribute('aria-invalid')).toBe(false);
  });
});
