import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ApiClient } from '../api/api-client';
import { authInterceptor } from './auth-interceptor';
import { AuthService } from './auth-service';
import { MeDto } from './models';
import { toStored, writeSession } from './session-store';
import { ME, ok, refused, sessionOf } from './testing';

/** Laisse passer les promesses en attente. */
const settle = () => new Promise((resolve) => setTimeout(resolve));
const unauthorized = { status: 401, statusText: 'Unauthorized' };

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function signIn(isPersonal = false, me: MeDto = ME): Promise<void> {
    const login = auth.login(ME.email, 'phrase fictive', isPersonal);
    http.expectOne('/api/auth/login').flush(
      ok({
        status: 'signed_in',
        session: sessionOf('s1'),
        challenge_id: null,
        device_token: null,
      }),
    );
    await settle();
    http.expectOne('/api/me').flush(ok(me));
    await login;
  }

  it("garde la session dans l'onglet, ou dans le navigateur sur un appareil personnel", async () => {
    await signIn();
    expect(sessionStorage.getItem('fa_session')).not.toBeNull();
    expect(localStorage.getItem('fa_session')).toBeNull();

    await signIn(true);
    expect(sessionStorage.getItem('fa_session')).toBeNull();
    expect(localStorage.getItem('fa_session')).not.toBeNull();
  });

  it("renvoie le jeton d'appareil à la connexion suivante de la même personne seulement", async () => {
    const login = auth.login(ME.email, 'phrase fictive', false);
    http
      .expectOne('/api/auth/login')
      .flush(
        ok({ status: 'code_required', session: null, challenge_id: 'c1', device_token: null }),
      );
    const pending = await login;
    expect(auth.isSignedIn()).toBe(false);

    const verify = auth.verifyCode(pending!, '123456');
    http.expectOne('/api/auth/verify-device').flush(
      ok({
        status: 'signed_in',
        session: sessionOf('s1'),
        challenge_id: null,
        device_token: 'appareil',
      }),
    );
    await settle();
    http.expectOne('/api/me').flush(ok(ME));
    await verify;

    const sent = (email: string) => {
      void auth.login(email, 'x', false).catch(() => undefined);
      const call = http.expectOne('/api/auth/login');
      call.flush(refused('auth.invalid_credentials'), unauthorized);
      return (call.request.body as { device_token: string | null }).device_token;
    };
    expect(sent(ME.email.toUpperCase())).toBe('appareil');
    expect(sent('autre@exemple.test')).toBeNull();
    expect(localStorage.getItem('fa_devices')).not.toContain('personne');
  });

  it("garde le jeton d'appareil d'une connexion dispensée de code", async () => {
    const login = auth.login(ME.email, 'phrase fictive', false);
    http.expectOne('/api/auth/login').flush(
      ok({
        status: 'signed_in',
        session: sessionOf('s1'),
        challenge_id: null,
        device_token: 'appareil',
      }),
    );
    await settle();
    http.expectOne('/api/me').flush(ok(ME));
    await login;

    void auth.login(ME.email, 'phrase fictive', false);
    const call = http.expectOne('/api/auth/login');
    expect((call.request.body as { device_token: string | null }).device_token).toBe('appareil');
  });

  it('rétablit une session gardée, en un seul appel', async () => {
    writeSession(localStorage, toStored(sessionOf('s1')));
    const both = Promise.all([auth.restore(), auth.restore()]);
    http.expectOne('/api/me').flush(ok(ME));
    expect(await both).toEqual([true, true]);
    expect(auth.me()?.email).toBe(ME.email);
  });

  it('oublie une session refusée, mais la garde si le service ne répond pas', async () => {
    writeSession(localStorage, toStored(sessionOf('s1')));
    let restoring = auth.restore();
    http.expectOne('/api/me').error(new ProgressEvent('error'));
    expect(await restoring).toBe(false);
    expect(localStorage.getItem('fa_session')).not.toBeNull();

    restoring = auth.restore();
    http.expectOne('/api/me').flush(refused('auth.unauthenticated'), unauthorized);
    expect(await restoring).toBe(false);
    expect(localStorage.getItem('fa_session')).toBeNull();
  });

  it("corrige l'heure fausse de l'appareil", () => {
    const server = {
      token: 'x',
      issued_at: '2020-01-01T10:00:00Z',
      expires_at: '2020-01-01T11:00:00Z',
      max_expires_at: '2020-01-01T22:00:00Z',
    };
    expect(Math.round((toStored(server).expiresAt - Date.now()) / 60_000)).toBe(60);
  });

  it('un 401 ferme la session et garde la page demandée', async () => {
    await signIn();
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/espace/reglages');

    const call = TestBed.inject(ApiClient).get('/admin/users');
    const request = http.expectOne('/api/admin/users');
    expect(request.request.headers.get('Authorization')).toBe(`Bearer ${sessionOf('s1').token}`);
    request.flush(refused('auth.unauthenticated'), unauthorized);
    await expect(call).rejects.toMatchObject({ code: 'auth.unauthenticated' });
    await settle();

    expect(auth.isSignedIn()).toBe(false);
    expect(router.url).toBe('/connexion?retour=%2Fespace%2Freglages&fin=1');
  });

  it('se déconnecte même sans réseau, et ferme les autres onglets de la même session', async () => {
    const other = new BroadcastChannel('fa_session');
    const received: unknown[] = [];
    other.onmessage = ({ data }: MessageEvent) => received.push(data);
    await signIn();

    other.postMessage({ type: 'closed', sid: 'autre' });
    await new Promise((resolve) => setTimeout(resolve, 30));
    expect(auth.isSignedIn()).toBe(true);

    const leaving = auth.logout();
    http.expectOne('/api/auth/logout').error(new ProgressEvent('error'));
    await leaving;
    await new Promise((resolve) => setTimeout(resolve, 30));
    expect(auth.isSignedIn()).toBe(false);
    expect(received).toEqual([{ type: 'closed', sid: 's1' }]);

    await signIn();
    other.postMessage({ type: 'closed', sid: 's1' });
    await new Promise((resolve) => setTimeout(resolve, 30));
    expect(auth.isSignedIn()).toBe(false);
    other.close();
  });
});
