import { Injectable, OnDestroy, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { GameMode, MatchFoundDto, QueueStatusDto } from '../core/api/duel.models';
import { MatchmakingClient } from '../core/realtime/matchmaking-client';
import { HUBS, REALTIME_CHANNEL_FACTORY, hubErrorMessage } from '../core/realtime/realtime-channel';

/** Duração de cada faixa de busca (seção 5.5). Espelha DuelRules.MatchmakingStep. */
export const WINDOW_STEP_SECONDS = 60;

/** Janela de rating depois de esperar: ±50, ±100, ±200, ±250 e +50 por minuto. Espelha DuelRules.MatchmakingWindow. */
export function matchmakingWindow(waitedSeconds: number): number {
  const step = Math.max(0, Math.floor(waitedSeconds / WINDOW_STEP_SECONDS));
  if (step === 0) return 50;
  if (step === 1) return 100;
  if (step === 2) return 200;
  return 250 + (step - 3) * 50;
}

/**
 * Fila do matchmaking (MatchmakingHub). O servidor mede o tempo e decide o pareamento; aqui o
 * relógio local só anima a contagem entre dois QueueStatus (que chegam a cada 5 s).
 */
@Injectable({ providedIn: 'root' })
export class MatchmakingService implements OnDestroy {
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly router = inject(Router);

  readonly searching = signal(false);
  readonly status = signal<QueueStatusDto | null>(null);
  readonly error = signal<string | null>(null);
  /** Segundos de espera exibidos: o último valor do servidor mais o tempo local desde então. */
  readonly waitedSeconds = signal(0);

  /** Faixa atual ±N. Entre dois QueueStatus segue a mesma regra do servidor; o próximo status corrige. */
  readonly window = computed(() => matchmakingWindow(this.waitedSeconds()));
  readonly nextWindow = computed(() => matchmakingWindow(this.waitedSeconds() + WINDOW_STEP_SECONDS));
  /** Quanto da faixa atual já passou, de 0 a 1. */
  readonly stepProgress = computed(() => (this.waitedSeconds() % WINDOW_STEP_SECONDS) / WINDOW_STEP_SECONDS);

  private client: MatchmakingClient | null = null;
  private ticker: ReturnType<typeof setInterval> | null = null;

  async enter(mode: GameMode): Promise<void> {
    if (this.searching()) {
      return;
    }

    this.error.set(null);
    this.status.set(null);
    this.waitedSeconds.set(0);
    this.searching.set(true);

    const client = new MatchmakingClient(this.createChannel(HUBS.matchmaking));
    this.client = client;

    client.onQueueStatus(status => {
      this.status.set(status);
      this.waitedSeconds.set(status.waitedSeconds);
    });
    client.onMatchFound(found => void this.matchFound(found));
    client.onClose(error => {
      if (this.client === client && this.searching()) {
        this.fail(error ? hubErrorMessage(error) : 'A conexão com a fila caiu. Tente de novo.');
      }
    });

    try {
      await client.start();
      await client.enterQueue(mode);
      this.startTicker();
    } catch (error) {
      this.fail(hubErrorMessage(error));
    }
  }

  /** Cancela a busca: sai da fila e fecha a conexão (fechar também tira da fila no servidor). */
  async leave(): Promise<void> {
    const client = this.client;
    this.reset();
    if (!client) {
      return;
    }
    try {
      await client.leaveQueue();
    } catch {
      // A conexão já pode ter caído; ao fechar, o servidor tira o jogador da fila.
    }
    await client.stop();
  }

  ngOnDestroy(): void {
    void this.leave();
  }

  private async matchFound(found: MatchFoundDto): Promise<void> {
    const client = this.client;
    this.reset();
    await client?.stop();
    await this.router.navigate(['/duelo', found.matchId]);
  }

  private fail(message: string): void {
    const client = this.client;
    this.reset();
    this.error.set(message);
    void client?.stop();
  }

  private reset(): void {
    this.client = null;
    this.searching.set(false);
    if (this.ticker) {
      clearInterval(this.ticker);
      this.ticker = null;
    }
  }

  private startTicker(): void {
    this.ticker = setInterval(() => this.waitedSeconds.update(s => s + 1), 1000);
  }
}
