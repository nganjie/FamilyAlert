export type Permission =
  | 'read_cases'
  | 'view_caller_contacts'
  | 'edit_cases'
  | 'submit_releases'
  | 'approve_releases'
  | 'publish_releases'
  | 'withdraw_publications'
  | 'record_feedback'
  | 'review_matches'
  | 'close_cases'
  | 'administer';

export interface MeDto {
  id: string;
  is_super_admin: boolean;
  email: string;
  name: string | null;
  phone: string | null;
  establishment_id: string | null;
  establishment_name: string | null;
  permissions: Permission[];
}

export interface SessionDto {
  token: string;
  issued_at: string;
  expires_at: string;
  max_expires_at: string;
}

export interface SignInDto {
  status: 'signed_in' | 'code_required';
  session: SessionDto | null;
  challenge_id: string | null;
  device_token: string | null;
}
