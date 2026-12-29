import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app-routing-module';
import { MeDto } from './core/auth/models';
import { toStored, writeSession } from './core/auth/session-store';
import { ME, ok, sessionOf } from './core/auth/testing';

const SUPER_ADMIN: MeDto = {
  ...ME,
  is_super_admin: true,
  name: null,
  phone: null,
  establishment_id: null,
  establishment_name: null,
  permissions: [],
};
const ADMIN: MeDto = { ...ME, permissions: ['administer'] };

describe('Accès aux espaces', () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  /** Ouvre une adresse, connecté ou non, et renvoie l'adresse finale et le titre affiché. */
  async function open(url: string, me: MeDto | null): Promise<[string, string | undefined]> {
    const http = TestBed.inject(HttpTestingController);
    if (me !== null) {
      writeSession(sessionStorage, toStored(sessionOf('s1')));
    }

    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl(url);
    if (me !== null) {
      await vi.waitFor(() => http.expectOne('/api/me').flush(ok(me)));
    }

    await navigation;
    await harness.fixture.whenStable();
    return [
      TestBed.inject(Router).url,
      harness.fixture.nativeElement.querySelector('h1')?.textContent?.trim(),
    ];
  }

  it.each([
    ['/', '/', 'Rechercher un proche'],
    ['/adresse-inconnue', '/', 'Rechercher un proche'],
    ['/inscrire-un-etablissement', '/inscrire-un-etablissement', 'Inscrire un établissement'],
    ['/mot-de-passe-oublie', '/mot-de-passe-oublie', 'Mot de passe oublié'],
    ['/espace/mon-compte', '/connexion?retour=%2Fespace%2Fmon-compte', 'Connexion'],
    ['/superadmin', '/connexion?retour=%2Fsuperadmin', 'Connexion'],
  ])('sans connexion, %s mène à %s', async (url, finalUrl, title) => {
    expect(await open(url, null)).toEqual([finalUrl, title]);
  });

  it.each([
    ['/espace', ME, '/espace', 'Bonjour Personne fictive'],
    ['/espace/reglages', ME, '/espace', 'Bonjour Personne fictive'],
    ['/espace/reglages', ADMIN, '/espace/reglages/utilisateurs', 'Réglages'],
    ['/superadmin', ME, '/espace', 'Bonjour Personne fictive'],
    ['/espace', SUPER_ADMIN, '/superadmin/etablissements', 'Établissements'],
    ['/connexion', SUPER_ADMIN, '/superadmin/etablissements', 'Établissements'],
    ['/connexion?retour=/espace/mon-compte', ME, '/espace/mon-compte', 'Mon compte'],
    ['/connexion?retour=//autre.test', ME, '/espace', 'Bonjour Personne fictive'],
  ])('connecté, %s mène au bon espace', async (url, me, finalUrl, title) => {
    expect(await open(url, me)).toEqual([finalUrl, title]);
  });
});
