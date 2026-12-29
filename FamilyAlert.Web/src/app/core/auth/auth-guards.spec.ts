import { safeReturnUrl } from './auth-guards';

describe('safeReturnUrl', () => {
  it.each(['/espace', '/espace/reglages?q=a'])('accepte %s', (url) =>
    expect(safeReturnUrl(url)).toBe(url),
  );

  it.each([null, '', 'https://autre.test', '//autre.test', '/\\autre.test', '/connexion?retour=/'])(
    'refuse %s',
    (url) => expect(safeReturnUrl(url)).toBeNull(),
  );
});
