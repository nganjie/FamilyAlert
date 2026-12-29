import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth-service';
import { Permission } from '../../core/auth/models';
import { ME } from '../../core/auth/testing';
import { CasesApi } from '../../workspace/data-access/cases-api';
import { WorkspaceModule } from '../../workspace/workspace-module';
import { WorkspaceShell } from '../../workspace/shell/workspace-shell';

@Component({ template: '<button type="button" id="inside">Dedans</button>' })
class Page {}

describe('Cadre des espaces connectés', () => {
  let fixture: ComponentFixture<WorkspaceShell>;
  let page: HTMLElement;
  const logout = vi.fn();
  const list = (total: number) => ({ total, cases: [] });
  const toDo = vi.fn();
  const side = () => page.querySelector<HTMLElement>('nav[aria-label="Menu principal"]')!;
  const bar = () => page.querySelector<HTMLElement>('nav[aria-label="Accès rapides"]')!;
  const texts = (root: HTMLElement) =>
    [...root.querySelectorAll('a, button')].map((e) => e.textContent.trim());
  const menu = () => bar().querySelector<HTMLButtonElement>('button')!;

  async function open(permissions: Permission[], toApprove = 0, toCorrect = 0): Promise<void> {
    toDo.mockReset().mockResolvedValue({
      to_approve: list(toApprove),
      to_correct: list(toCorrect),
      to_publish: list(0),
      to_check: list(0),
      quiet: list(0),
      feedback: { total: 0, feedbacks: [] },
    });
    TestBed.configureTestingModule({
      imports: [WorkspaceModule],
      providers: [
        provideRouter([
          { path: 'espace', component: Page },
          { path: 'espace/reglages', component: Page },
          { path: 'espace/mon-compte', component: Page },
        ]),
        { provide: CasesApi, useValue: { toDo } },
        {
          provide: AuthService,
          useValue: {
            me: signal({ ...ME, permissions }),
            current: signal(null),
            can: (p: Permission) => permissions.includes(p),
            logout,
          },
        },
      ],
    });
    fixture = TestBed.createComponent(WorkspaceShell);
    page = fixture.nativeElement as HTMLElement;
    document.body.append(page);
    // L'écran simulé fait 1024 px : la barre du bas y serait masquée, donc sans focus possible.
    page.querySelector<HTMLElement>('.bar')!.style.display = 'flex';
    await TestBed.inject(Router).navigateByUrl('/espace');
    await fixture.whenStable();
  }

  it('ne montre une entrée non autorisée ni dans le menu ni dans la barre, sans case vide', async () => {
    await open(['read_cases']);
    expect(texts(side())).toEqual(['Accueil', 'Dossiers', 'Appels', 'Résultats']);
    expect(texts(bar())).toEqual(['Accueil', 'Dossiers', 'Appels', 'Résultats', 'Menu']);
  });

  it('compte ce qui attend la personne, et seulement si elle voit les dossiers', async () => {
    await open(['read_cases'], 2, 1);
    expect(texts(side())[0]).toBe('Accueil 3 à faire');
    expect(texts(bar())[0]).toBe('Accueil3 à faire');

    TestBed.resetTestingModule();
    await open(['administer']);
    expect(toDo).not.toHaveBeenCalled();
  });

  it("signale l'entrée active dans les deux formats", async () => {
    await open(['administer']);
    expect(texts(bar())).toEqual(['Accueil', 'Résultats', 'Réglages', 'Menu']);
    await TestBed.inject(Router).navigateByUrl('/espace/reglages');
    await fixture.whenStable();
    for (const root of [side(), bar()]) {
      const current = root.querySelectorAll('[aria-current=page]');
      expect([...current].map((e) => e.textContent.trim())).toEqual(['Réglages']);
    }
  });

  it('ouvre le menu sur mobile, isole la page, puis le referme par Échap ou en changeant de page', async () => {
    await open(['read_cases']);
    const main = page.querySelector('main')!;
    expect(menu().getAttribute('aria-expanded')).toBe('false');

    menu().click();
    await fixture.whenStable();
    expect(menu().getAttribute('aria-expanded')).toBe('true');
    expect(main.hasAttribute('inert')).toBe(true);

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await fixture.whenStable();
    expect(main.hasAttribute('inert')).toBe(false);
    expect(document.activeElement).toBe(menu());

    menu().click();
    await fixture.whenStable();
    page.querySelector<HTMLAnchorElement>('a[href="/espace/mon-compte"]')!.click();
    await fixture.whenStable();
    expect(main.hasAttribute('inert')).toBe(false);
    expect(document.activeElement).toBe(main);
  });

  it('permet de se déconnecter et de sauter le menu', async () => {
    await open(['read_cases']);
    page.querySelector<HTMLAnchorElement>('fa-skip-link a')!.click();
    expect(document.activeElement).toBe(page.querySelector('main'));
    [...page.querySelectorAll('button')]
      .find((b) => b.textContent.includes('Se déconnecter'))!
      .click();
    expect(logout).toHaveBeenCalledOnce();
  });
});
