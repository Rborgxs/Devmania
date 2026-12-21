import { InjectionToken } from '@angular/core';

export interface RealtimeChannel {
  start(): Promise<void>;
  stop(): Promise<void>;
  invoke<T = void>(method: string, ...args: unknown[]): Promise<T>;
  on<T>(event: string, handler: (payload: T) => void): void;
  onReconnecting(handler: () => void): void;
  onReconnected(handler: () => void): void;
  onClose(handler: (error?: Error) => void): void;
}

export type RealtimeChannelFactory = (hubPath: string) => RealtimeChannel;

export const RECONNECT_DELAYS_MS = [0, 2000, 5000, 10000, 10000];

export const HUBS = {
  matchmaking: '/hubs/matchmaking',
  duel: '/hubs/duel',
  world: '/hubs/world',
  guild: '/hubs/guild'
} as const;

export const REALTIME_CHANNEL_FACTORY = new InjectionToken<RealtimeChannelFactory>('REALTIME_CHANNEL_FACTORY');

export function hubErrorMessage(error: unknown): string {
  const raw = error instanceof Error ? error.message : String(error ?? '');
  const marker = 'HubException: ';
  const index = raw.indexOf(marker);
  if (index >= 0) {
    return raw.slice(index + marker.length).trim();
  }
  if (/connection|websocket|negotiat|fetch/i.test(raw)) {
    return 'Não foi possível falar com o servidor. Confira sua conexão.';
  }
  return raw || 'Algo deu errado. Tente de novo.';
}
