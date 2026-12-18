import { InjectionToken } from '@angular/core';

/**
 * Conexão com um hub do SignalR, por trás de uma interface pequena para os services serem
 * testados com um canal falso. O servidor identifica o jogador pelo JWT (claim sub), não pela
 * conexão: reconectar mantém o mesmo jogador (seção 9.4).
 */
export interface RealtimeChannel {
  start(): Promise<void>;
  stop(): Promise<void>;
  invoke<T = void>(method: string, ...args: unknown[]): Promise<T>;
  /** Registra um handler. Pode ser chamado antes do start. */
  on<T>(event: string, handler: (payload: T) => void): void;
  /** A conexão caiu e o cliente está tentando voltar sozinho. */
  onReconnecting(handler: () => void): void;
  /** Voltou: quem usa deve pedir o estado de novo ao servidor. */
  onReconnected(handler: () => void): void;
  /** Fechou de vez (as tentativas acabaram ou stop foi chamado). */
  onClose(handler: (error?: Error) => void): void;
}

export type RealtimeChannelFactory = (hubPath: string) => RealtimeChannel;

/**
 * Tentativas de reconexão: 0, 2, 5, 10 e 10 s. Somam 27 s, dentro dos 30 s que o servidor espera
 * antes de contar a queda como desistência.
 */
export const RECONNECT_DELAYS_MS = [0, 2000, 5000, 10000, 10000];

/** Caminhos dos hubs. Em desenvolvimento o proxy do ng serve repassa /hubs (WebSocket) para a API. */
export const HUBS = {
  matchmaking: '/hubs/matchmaking',
  duel: '/hubs/duel',
  world: '/hubs/world'
} as const;

/**
 * Fábrica de canais. A implementação real (SignalR) é registrada por provideRealtime() no
 * app.config; os testes registram um canal falso. Este arquivo só importa @angular/core para
 * poder entrar no providersFile dos testes.
 */
export const REALTIME_CHANNEL_FACTORY = new InjectionToken<RealtimeChannelFactory>('REALTIME_CHANNEL_FACTORY');

/**
 * Mensagem para o jogador a partir de um erro do hub. O servidor converte as regras do jogo em
 * HubException com o texto em português; o cliente recebe "...HubException: <texto>".
 */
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
