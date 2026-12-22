import { DestroyRef, Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { TournamentApi } from '../core/api/tournament-api';
import { Tournament, TournamentBoard, TournamentMatch, TournamentPlayer } from '../core/api/tournament.models';
import { toApiError } from '../core/api/api-error';
import { AuthService } from './auth';

// Com Pronto pendente, consulta a chave a cada 5 s (doc 4.15); fora disso, a cada minuto. Para quando a tela sai.
export const FAST_POLL_MS = 5000;
export const SLOW_POLL_MS = 60000;

export type TournamentCardState = 'none' | 'open' | 'registered' | 'match' | 'ready' | 'running' | 'blocked';

export interface BracketRound {
  round: number;
  name: string;
  matches: TournamentMatch[];
}

const WEEKDAY = ['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'];

function hourLabel(iso: string): string {
  const d = new Date(iso);
  return d.getMinutes() === 0 ? `${d.getHours()}h` : `${d.getHours()}h${String(d.getMinutes()).padStart(2, '0')}`;
}

// Estado do torneio da semana para a Arena (card e pop-up). Fornecido pelo componente: o polling vive com a tela.
@Injectable()
export class TournamentStore {
  private readonly api = inject(TournamentApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private timer: ReturnType<typeof setTimeout> | null = null;

  readonly board = signal<TournamentBoard | null>(null);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly now = signal(Date.now());
  readonly polling = signal<number | null>(null);

  readonly myId = computed(() => this.auth.player()?.userId ?? null);
  readonly live = computed(() => this.board()?.live ?? null);
  readonly upcoming = computed(() => this.board()?.upcoming ?? null);
  // O torneio mostrado: o que está rodando ou o próximo com inscrições.
  readonly current = computed<Tournament | null>(() => this.live() ?? this.upcoming());

  readonly bracket = computed<BracketRound[]>(() => {
    const t = this.current();
    if (!t || t.matches.length === 0) return [];
    return t.rounds.map(r => ({
      round: r.round,
      name: r.name,
      matches: t.matches.filter(m => m.round === r.round).sort((a, b) => a.slot - b.slot)
    }));
  });

  readonly myMatch = computed<TournamentMatch | null>(() => {
    const live = this.live();
    const me = this.myId();
    if (!live || live.status !== 'Running' || !me) return null;
    return live.matches.find(m => m.result === 'Pending' && m.matchId === null && (m.playerA?.userId === me || m.playerB?.userId === me)) ?? null;
  });

  readonly myRound = computed(() => {
    const match = this.myMatch();
    return match ? (this.live()?.rounds.find(r => r.round === match.round) ?? null) : null;
  });

  readonly opponent = computed<TournamentPlayer | null>(() => {
    const match = this.myMatch();
    if (!match) return null;
    return match.playerA?.userId === this.myId() ? match.playerB : match.playerA;
  });

  readonly iAmReady = computed(() => {
    const match = this.myMatch();
    if (!match) return false;
    return match.playerA?.userId === this.myId() ? match.readyA : match.readyB;
  });

  readonly readyOpen = computed(() => {
    const match = this.myMatch();
    const round = this.myRound();
    if (!match || !round || !match.playerA || !match.playerB) return false;
    const now = this.now();
    return now >= Date.parse(round.startsAt) && now < Date.parse(match.readyDeadline);
  });

  readonly state = computed<TournamentCardState>(() => {
    const t = this.current();
    if (!t) return 'none';
    if (this.myMatch()) return this.readyOpen() ? 'ready' : 'match';
    if (t.status === 'Open') {
      if (t.isRegistered) return 'registered';
      return t.canRegister ? 'open' : 'blocked';
    }
    return 'running';
  });

  // Linha de estado do card ("Inscrições até sex 18h · 5/8 inscritos").
  readonly stateLabel = computed(() => {
    const t = this.current();
    const count = t ? `${t.entries}/${t.capacity} inscritos` : '';
    switch (this.state()) {
      case 'none': return 'Próximo torneio no domingo';
      case 'open': {
        const closes = new Date(t!.registrationClosesAt);
        return `Inscrições até ${WEEKDAY[closes.getDay()]} ${hourLabel(t!.registrationClosesAt)} · ${count}`;
      }
      case 'registered': return `Você está inscrito · ${count}`;
      case 'match': return `Sua partida: ${hourLabel(this.myRound()!.startsAt)}`;
      case 'ready': return this.iAmReady() ? 'Pronto! Esperando o adversário' : 'Sua partida começou: confirme o Pronto';
      case 'blocked': return t!.blockedReason ?? 'Inscrições fechadas';
      default: return 'Torneio em andamento';
    }
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stop());
  }

  start(): void {
    if (!this.isBrowser) {
      this.loading.set(false);
      return;
    }
    this.refresh();
  }

  register(): void {
    const t = this.current();
    if (t) this.run(this.api.register(t.id), board => this.apply(board));
  }

  unregister(): void {
    const t = this.current();
    if (t) this.run(this.api.unregister(t.id), board => this.apply(board));
  }

  ready(): void {
    const match = this.myMatch();
    if (!match) return;
    this.run(this.api.ready(match.id), ready => {
      if (ready.matchId) void this.router.navigate(['/duelo', ready.matchId]);
      else this.refresh();
    });
  }

  isMe(player: { userId: string } | null): boolean {
    return !!player && player.userId === this.myId();
  }

  refresh(): void {
    this.api.board().subscribe({
      next: board => this.apply(board),
      error: err => {
        this.loading.set(false);
        this.error.set(toApiError(err).message);
        this.schedule(SLOW_POLL_MS);
      }
    });
  }

  stop(): void {
    if (this.timer !== null) {
      clearTimeout(this.timer);
      this.timer = null;
    }
    this.polling.set(null);
  }

  private apply(board: TournamentBoard): void {
    this.board.set(board);
    this.loading.set(false);
    this.now.set(Date.now());

    const duel = board.live?.myMatchId;
    if (duel) {
      this.stop();
      void this.router.navigate(['/duelo', duel]);
      return;
    }

    this.schedule(this.myMatch() ? FAST_POLL_MS : SLOW_POLL_MS);
  }

  private schedule(delay: number): void {
    if (!this.isBrowser) return;
    this.stop();
    this.polling.set(delay);
    this.timer = setTimeout(() => this.refresh(), delay);
  }

  private run<T>(request: Observable<T>, done: (value: T) => void): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    request.subscribe({
      next: value => {
        this.busy.set(false);
        done(value);
      },
      error: err => {
        this.busy.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }
}
