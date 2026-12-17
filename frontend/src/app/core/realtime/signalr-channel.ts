import { PLATFORM_ID, Provider, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import type { HubConnection } from '@microsoft/signalr';
import { AuthService } from '../../services/auth';
import { REALTIME_CHANNEL_FACTORY, RECONNECT_DELAYS_MS, RealtimeChannel, RealtimeChannelFactory } from './realtime-channel';

/** Registra o canal real do SignalR (app.config). No servidor (SSR), abrir um canal é erro. */
export function provideRealtime(): Provider {
  return {
    provide: REALTIME_CHANNEL_FACTORY,
    useFactory: (): RealtimeChannelFactory => {
      const auth = inject(AuthService);
      const isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
      return (hubPath: string) => {
        if (!isBrowser) {
          throw new Error('O SignalR só roda no navegador.');
        }
        return new SignalRChannel(hubPath, () => auth.token() ?? '');
      };
    }
  };
}

/** Implementação real. O pacote do SignalR é carregado só quando a conexão abre. */
class SignalRChannel implements RealtimeChannel {
  private connection: HubConnection | null = null;
  private readonly handlers: [string, (payload: unknown) => void][] = [];
  private readonly reconnecting: (() => void)[] = [];
  private readonly reconnected: (() => void)[] = [];
  private readonly closed: ((error?: Error) => void)[] = [];

  constructor(
    private readonly hubPath: string,
    private readonly token: () => string
  ) {}

  async start(): Promise<void> {
    if (this.connection) {
      return;
    }

    const signalR = await import('@microsoft/signalr');
    const connection = new signalR.HubConnectionBuilder()
      .withUrl(this.hubPath, { accessTokenFactory: this.token })
      .withAutomaticReconnect(RECONNECT_DELAYS_MS)
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    for (const [event, handler] of this.handlers) {
      connection.on(event, handler);
    }
    connection.onreconnecting(() => this.reconnecting.forEach(h => h()));
    connection.onreconnected(() => this.reconnected.forEach(h => h()));
    connection.onclose(error => this.closed.forEach(h => h(error)));

    this.connection = connection;
    await connection.start();
  }

  async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    await connection?.stop();
  }

  invoke<T = void>(method: string, ...args: unknown[]): Promise<T> {
    if (!this.connection) {
      return Promise.reject(new Error('Sem conexão com o servidor.'));
    }
    return this.connection.invoke<T>(method, ...args);
  }

  on<T>(event: string, handler: (payload: T) => void): void {
    const untyped = handler as (payload: unknown) => void;
    this.handlers.push([event, untyped]);
    this.connection?.on(event, untyped);
  }

  onReconnecting(handler: () => void): void {
    this.reconnecting.push(handler);
  }

  onReconnected(handler: () => void): void {
    this.reconnected.push(handler);
  }

  onClose(handler: (error?: Error) => void): void {
    this.closed.push(handler);
  }
}
