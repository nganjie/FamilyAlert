import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiClient } from '../api/api-client';
import { ApiError } from '../api/api-error';
import { MeDto, Permission, SessionDto, SignInDto } from './models';
import {
  clearSession,
  readDevice,
  readSession,
  sessionId,
  StoredSession,
  toStored,
  writeDevice,
  writeSession,
} from './session-store';

type TabMessage =
  { type: 'closed'; sid: string } | { type: 'renewed'; sid: string; session: StoredSession };

/** Défi en attente d'un code. */
export interface PendingCode {
  challengeId: string;
  email: string;
  isPersonalDevice: boolean;
}

/**
 * Session de l'utilisateur : un seul jeton, sans cookie. Il reste dans l'onglet, ou dans le navigateur si la
 * personne a indiqué que l'appareil lui appartient.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);
  private readonly tabs = new BroadcastChannel('fa_session');
  private readonly session = signal<StoredSession | null>(null);
  private readonly account = signal<MeDto | null>(null);
  private storage: Storage = sessionStorage;
  private restoring: Promise<boolean> | null = null;
  private renewing: Promise<void> | null = null;

  readonly me = this.account.asReadonly();
  readonly current = this.session.asReadonly();
  readonly isSignedIn = computed(() => this.account() !== null);

  constructor() {
    this.tabs.onmessage = ({ data }: MessageEvent<TabMessage>) => this.onTabMessage(data);
    inject(DestroyRef).onDestroy(() => this.tabs.close());
  }

  token(): string | null {
    return this.session()?.token ?? null;
  }

  can(permission: Permission): boolean {
    return this.account()?.permissions.includes(permission) ?? false;
  }

  /** Accueil de la personne connectée. */
  home(): string {
    return this.account()?.is_super_admin ? '/superadmin' : '/espace';
  }

  /** Rétablit la session gardée par le navigateur. Faux s'il n'y en a pas, ou si le service ne répond pas. */
  restore(): Promise<boolean> {
    if (this.isSignedIn()) {
      return Promise.resolve(true);
    }

    this.restoring ??= this.tryRestore().finally(() => (this.restoring = null));
    return this.restoring;
  }

  /** Renvoie le défi si un code est demandé, ou `null` si la personne est connectée. */
  async login(
    email: string,
    password: string,
    isPersonalDevice: boolean,
  ): Promise<PendingCode | null> {
    const reply = await this.api.post<SignInDto>('/auth/login', {
      email,
      password,
      is_personal_device: isPersonalDevice,
      device_token: readDevice(email),
    });
    if (reply.status === 'code_required') {
      return { challengeId: reply.challenge_id!, email, isPersonalDevice };
    }

    if (reply.device_token) {
      writeDevice(email, reply.device_token);
    }

    await this.start(reply.session!, isPersonalDevice);
    return null;
  }

  async verifyCode(pending: PendingCode, code: string): Promise<void> {
    const reply = await this.api.post<SignInDto>('/auth/verify-device', {
      challenge_id: pending.challengeId,
      code,
      is_personal_device: pending.isPersonalDevice,
    });
    writeDevice(pending.email, reply.device_token!);
    await this.start(reply.session!, pending.isPersonalDevice);
  }

  async reloadMe(): Promise<void> {
    this.account.set(await this.api.get<MeDto>('/me'));
  }

  /** Repousse la fin de la session. Une panne du réseau ne la ferme pas. */
  renew(): Promise<void> {
    this.renewing ??= this.tryRenew().finally(() => (this.renewing = null));
    return this.renewing;
  }

  async logout(): Promise<void> {
    try {
      await this.api.post('/auth/logout');
    } catch {
      // Sans réseau, le jeton est quand même effacé d'ici ; la session finira d'elle-même.
    }

    this.close();
    await this.router.navigateByUrl('/connexion');
  }

  /** Session finie : retour à la connexion, puis à la page en cours. */
  expire(): void {
    if (this.session() === null) {
      return;
    }

    this.close();
    void this.router.navigate(['/connexion'], {
      queryParams: { retour: this.router.url, fin: 1 },
    });
  }

  private async tryRestore(): Promise<boolean> {
    const stored = readSession();
    if (stored === null) {
      clearSession();
      return false;
    }

    this.storage = stored.storage;
    this.session.set(stored.session);
    try {
      await this.reloadMe();
      return true;
    } catch (error) {
      this.session.set(null);
      if (ApiError.from(error).status === 401) {
        clearSession();
      }

      return false;
    }
  }

  private async start(session: SessionDto, isPersonalDevice: boolean): Promise<void> {
    clearSession();
    this.storage = isPersonalDevice ? localStorage : sessionStorage;
    this.keep(toStored(session));
    try {
      await this.reloadMe();
    } catch (error) {
      this.close();
      throw error;
    }
  }

  private async tryRenew(): Promise<void> {
    try {
      const session = toStored(await this.api.post<SessionDto>('/auth/refresh'));
      if (this.session() === null) {
        return;
      }

      this.keep(session);
      this.tell({ type: 'renewed', sid: sessionId(session.token)!, session });
    } catch {
      // Un refus (401) a déjà fermé la session dans l'intercepteur.
    }
  }

  private keep(session: StoredSession): void {
    this.session.set(session);
    writeSession(this.storage, session);
  }

  private close(tellOthers = true): void {
    const token = this.token();
    this.session.set(null);
    this.account.set(null);
    clearSession();
    const sid = token === null ? null : sessionId(token);
    if (tellOthers && sid !== null) {
      this.tell({ type: 'closed', sid });
    }
  }

  private tell(message: TabMessage): void {
    this.tabs.postMessage(message);
  }

  private onTabMessage(message: TabMessage): void {
    const token = this.token();
    if (token === null || sessionId(token) !== message.sid) {
      return;
    }

    if (message.type === 'renewed') {
      this.keep(message.session);
      return;
    }

    this.close(false);
    void this.router.navigateByUrl('/connexion');
  }
}
