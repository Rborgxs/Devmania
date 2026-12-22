import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Observable, firstValueFrom, tap } from 'rxjs';
import { AuthApi } from '../core/api/auth-api';
import { AuthResponse, PlayerMe, RegisterRequest } from '../core/api/api.models';
import { WalletService } from './wallet';

const STORAGE_KEY = 'devmania.session';

interface StoredSession {
  token: string;
  expiresAt: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(AuthApi);
  private readonly wallet = inject(WalletService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly session = signal<StoredSession | null>(this.restore());

  readonly player = signal<PlayerMe | null>(null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly isAuthenticated = computed(() => {
    const session = this.session();
    return session !== null && new Date(session.expiresAt).getTime() > Date.now();
  });

  login(login: string, password: string): Observable<AuthResponse> {
    return this.api.login(login, password).pipe(tap(response => this.start(response)));
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.api.register(request).pipe(tap(response => this.start(response)));
  }

  refreshPlayer(): Observable<PlayerMe> {
    return this.api.me().pipe(tap(player => this.setPlayer(player)));
  }

  // O player já carregado, ou um /me só, compartilhado por quem pedir (reload: a tela abre antes do perfil chegar).
  whenPlayer(): Promise<PlayerMe | null> {
    const current = this.player();
    if (current) return Promise.resolve(current);
    if (!this.isAuthenticated()) return Promise.resolve(null);
    this.pending ??= firstValueFrom(this.refreshPlayer())
      .catch(() => null)
      .finally(() => (this.pending = null));
    return this.pending;
  }

  private pending: Promise<PlayerMe | null> | null = null;

  setPlayer(player: PlayerMe): void {
    this.player.set(player);
    this.wallet.setBalance(player.gold, player.jewels);
  }

  logout(): void {
    this.session.set(null);
    this.player.set(null);
    this.wallet.setBalance(0, 0);
    if (this.isBrowser) {
      localStorage.removeItem(STORAGE_KEY);
    }
  }

  // Token novo depois de trocar a senha: a sessão continua neste navegador.
  replaceSession(response: AuthResponse): void {
    this.start(response);
  }

  // Quando esta sessão começou (o "iat" do token), para "Conectado desde".
  sessionStartedAt(): Date | null {
    const token = this.token();
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))) as { iat?: number };
      return payload.iat ? new Date(payload.iat * 1000) : null;
    } catch {
      return null;
    }
  }

  private start(response: AuthResponse): void {
    const session: StoredSession = { token: response.accessToken, expiresAt: response.expiresAt };
    this.session.set(session);
    this.setPlayer(response.player);
    if (this.isBrowser) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    }
  }

  private restore(): StoredSession | null {
    if (!this.isBrowser) {
      return null;
    }

    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      const session = raw ? (JSON.parse(raw) as StoredSession) : null;
      if (session && new Date(session.expiresAt).getTime() > Date.now()) {
        return session;
      }
    } catch {
      // Sessão corrompida: começa deslogado.
    }

    localStorage.removeItem(STORAGE_KEY);
    return null;
  }
}
