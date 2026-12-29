import { SessionDto } from './models';

/** Session gardée par le navigateur. Les échéances sont converties à l'heure de l'appareil, qui peut être fausse. */
export interface StoredSession {
  token: string;
  expiresAt: number;
  maxExpiresAt: number;
}

const SESSION_KEY = 'fa_session';
const DEVICES_KEY = 'fa_devices';

export function toStored(session: SessionDto): StoredSession {
  const shift = Date.now() - Date.parse(session.issued_at);
  return {
    token: session.token,
    expiresAt: Date.parse(session.expires_at) + shift,
    maxExpiresAt: Date.parse(session.max_expires_at) + shift,
  };
}

export function readSession(): { session: StoredSession; storage: Storage } | null {
  for (const storage of [sessionStorage, localStorage]) {
    const session = parse<StoredSession>(storage.getItem(SESSION_KEY));
    if (typeof session?.token === 'string' && session.expiresAt > Date.now()) {
      return { session, storage };
    }
  }

  return null;
}

export function writeSession(storage: Storage, session: StoredSession): void {
  storage.setItem(SESSION_KEY, JSON.stringify(session));
}

export function clearSession(): void {
  sessionStorage.removeItem(SESSION_KEY);
  localStorage.removeItem(SESSION_KEY);
}

/** Identifiant de session du jeton : deux onglets de la même session le partagent. */
export function sessionId(token: string): string | null {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    return (JSON.parse(atob(payload)) as { sid?: string }).sid ?? null;
  } catch {
    return null;
  }
}

/** Jetons d'appareil reconnu, un par compte : plusieurs personnes peuvent partager un ordinateur. */
export function readDevice(email: string): string | null {
  return (
    parse<Record<string, string>>(localStorage.getItem(DEVICES_KEY))?.[deviceKey(email)] ?? null
  );
}

export function writeDevice(email: string, token: string): void {
  const devices = parse<Record<string, string>>(localStorage.getItem(DEVICES_KEY)) ?? {};
  localStorage.setItem(DEVICES_KEY, JSON.stringify({ ...devices, [deviceKey(email)]: token }));
}

/** Évite de laisser la liste des adresses en clair sur un ordinateur partagé. */
function deviceKey(email: string): string {
  let hash = 0x811c9dc5;
  for (const char of email.trim().toLowerCase()) {
    hash = Math.imul(hash ^ char.codePointAt(0)!, 0x01000193);
  }

  return (hash >>> 0).toString(36);
}

function parse<T>(json: string | null): T | null {
  try {
    return json === null ? null : (JSON.parse(json) as T);
  } catch {
    return null;
  }
}
