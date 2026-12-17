import type { RealtimeChannel } from '../core/realtime/realtime-channel';

export interface Invocation {
  method: string;
  args: unknown[];
}

/**
 * Canal falso do SignalR para os testes: grava as chamadas, devolve respostas configuradas e
 * deixa o teste disparar eventos do servidor e quedas de conexão.
 */
export class FakeRealtimeChannel implements RealtimeChannel {
  started = false;
  stopped = false;
  readonly invocations: Invocation[] = [];

  private readonly handlers = new Map<string, ((payload: unknown) => void)[]>();
  private readonly responses = new Map<string, (...args: unknown[]) => unknown>();
  private readonly failures = new Map<string, string>();
  private readonly reconnecting: (() => void)[] = [];
  private readonly reconnected: (() => void)[] = [];
  private readonly closed: ((error?: Error) => void)[] = [];

  /** Resposta de um método do hub (por exemplo, o estado do JoinMatch). */
  respond(method: string, response: (...args: unknown[]) => unknown): this {
    this.responses.set(method, response);
    return this;
  }

  /** Faz o método falhar como uma HubException do servidor. */
  fail(method: string, message: string): this {
    this.failures.set(method, message);
    return this;
  }

  async start(): Promise<void> {
    this.started = true;
  }

  async stop(): Promise<void> {
    this.stopped = true;
  }

  async invoke<T = void>(method: string, ...args: unknown[]): Promise<T> {
    this.invocations.push({ method, args });
    const failure = this.failures.get(method);
    if (failure) {
      throw new Error(`An unexpected error occurred invoking '${method}' on the server. HubException: ${failure}`);
    }
    return this.responses.get(method)?.(...args) as T;
  }

  on<T>(event: string, handler: (payload: T) => void): void {
    const list = this.handlers.get(event) ?? [];
    list.push(handler as (payload: unknown) => void);
    this.handlers.set(event, list);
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

  /** O servidor envia um evento. */
  emit(event: string, payload: unknown): void {
    for (const handler of this.handlers.get(event) ?? []) {
      handler(payload);
    }
  }

  simulateReconnecting(): void {
    this.reconnecting.forEach(h => h());
  }

  simulateReconnected(): void {
    this.reconnected.forEach(h => h());
  }

  simulateClose(error?: Error): void {
    this.closed.forEach(h => h(error));
  }

  calls(method: string): Invocation[] {
    return this.invocations.filter(i => i.method === method);
  }
}
