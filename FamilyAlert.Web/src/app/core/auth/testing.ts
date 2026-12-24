import { MeDto, SessionDto } from './models';

/** Données fictives des tests. */
export const ME: MeDto = {
  id: 'u1',
  is_super_admin: false,
  email: 'personne@exemple.test',
  name: 'Personne fictive',
  phone: '+237600000000',
  establishment_id: 'e1',
  establishment_name: 'Hôpital fictif',
  permissions: ['read_cases'],
};

export function tokenOf(sid: string): string {
  return `x.${btoa(JSON.stringify({ sid }))}.x`;
}

export function sessionOf(sid: string, minutes = 60, maxMinutes = 720): SessionDto {
  const at = (delay: number) => new Date(Date.now() + delay * 60_000).toISOString();
  return {
    token: tokenOf(sid),
    issued_at: at(0),
    expires_at: at(minutes),
    max_expires_at: at(maxMinutes),
  };
}

export const ok = <T>(data: T) => ({ success: true, error_code: null, data });
export const refused = (error_code: string) => ({ success: false, error_code, data: null });
