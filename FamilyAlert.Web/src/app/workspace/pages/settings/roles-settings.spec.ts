import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../../core/auth/auth-service';
import { AdminApi } from '../../data-access/admin-api';
import { WorkspaceModule } from '../../workspace-module';
import { RolesSettings } from './roles-settings';

describe('RolesSettings', () => {
  it('ajoute « Voir les dossiers » et exige au moins une action', async () => {
    const api = {
      roles: vi.fn().mockResolvedValue([]),
      createRole: vi.fn().mockResolvedValue('r1'),
    };
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        { provide: AdminApi, useValue: api },
        { provide: AuthService, useValue: { reloadMe: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(RolesSettings);
    const page = fixture.nativeElement as HTMLElement;
    const box = (label: string) =>
      [...page.querySelectorAll<HTMLLabelElement>('label.choice')]
        .find((l) => l.textContent.includes(label))!
        .querySelector('input')!;
    const send = async () => {
      page.querySelector('form')!.dispatchEvent(new Event('submit'));
      await fixture.whenStable();
    };
    await fixture.whenStable();
    page.querySelector('button')!.click();
    await fixture.whenStable();
    const name = page.querySelector<HTMLInputElement>('#role-name')!;
    name.value = 'Accueil';
    name.dispatchEvent(new Event('input'));

    await send();
    expect(page.textContent).toContain('Choisissez au moins une action.');
    expect(api.createRole).not.toHaveBeenCalled();

    box('Clôturer un dossier').click();
    await fixture.whenStable();
    expect(box('Voir les dossiers').checked).toBe(true);
    expect(box('Voir les dossiers').disabled).toBe(true);

    await send();
    expect(api.createRole).toHaveBeenCalledWith('Accueil', ['close_cases', 'read_cases']);
  });
});
