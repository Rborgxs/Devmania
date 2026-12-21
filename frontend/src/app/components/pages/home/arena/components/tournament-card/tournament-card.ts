import { Component, DestroyRef, OnInit, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { DatePipe, isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { TournamentApi } from '../../../../../../core/api/tournament-api';
import {
  TOURNAMENT_STATUS_LABEL,
  Tournament,
  TournamentBoard,
  TournamentMatch,
  TournamentPlayer
} from '../../../../../../core/api/tournament.models';
import { toApiError } from '../../../../../../core/api/api-error';
import { AuthService } from '../../../../../../services/auth';

// Enquanto o jogador tem partida esperando o Pronto, o card consulta a chave a cada 5 s; fora disso, a cada minuto.
export const FAST_POLL_MS = 5000;
export const SLOW_POLL_MS = 60000;

interface BracketRound {
  round: number;
  name: string;
  matches: TournamentMatch[];
}

@Component({
  selector: 'app-tournament-card',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './tournament-card.html',
  styleUrl: './tournament-card.css'
})
export class TournamentCard implements OnInit {
  private readonly api = inject(TournamentApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private timer: ReturnType<typeof setTimeout> | null = null;

  readonly board = signal<TournamentBoard | null>(null);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly now = signal(Date.now());

  readonly statusLabel = TOURNAMENT_STATUS_LABEL;
  readonly myId = computed(() => this.auth.player()?.userId ?? null);
  readonly live = computed(() => this.board()?.live ?? null);
  readonly upcoming = computed(() => this.board()?.upcoming ?? null);

  readonly bracket = computed<BracketRound[]>(() => {
    const live = this.live();
    if (!live) return [];
    return live.rounds.map(r => ({
      round: r.round,
      name: r.name,
      matches: live.matches.filter(m => m.round === r.round).sort((a, b) => a.slot - b.slot)
    }));
  });

  // A partida do jogador que ainda espera o Pronto.
  readonly myMatch = computed<TournamentMatch | null>(() => {
    const live = this.live();
    const me = this.myId();
    if (!live || live.status !== 'Running' || !me) return null;
    return (
      live.matches.find(
        m => m.result === 'Pending' && m.matchId === null && (m.playerA?.userId === me || m.playerB?.userId === me)
      ) ?? null
    );
  });

  readonly myRound = computed(() => {
    const match = this.myMatch();
    return match ? (this.live()?.rounds.find(r => r.round === match.round) ?? null) : null;
  });

  readonly opponent = computed<TournamentPlayer | null>(() => {
    const match = this.myMatch();
    const me = this.myId();
    if (!match) return null;
    return match.playerA?.userId === me ? match.playerB : match.playerA;
  });

  readonly iAmReady = computed(() => {
    const match = this.myMatch();
    const me = this.myId();
    if (!match) return false;
    return match.playerA?.userId === me ? match.readyA : match.readyB;
  });

  readonly readyOpen = computed(() => {
    const match = this.myMatch();
    const round = this.myRound();
    if (!match || !round || !match.playerA || !match.playerB) return false;
    const now = this.now();
    return now >= Date.parse(round.startsAt) && now < Date.parse(match.readyDeadline);
  });

  ngOnInit(): void {
    if (!this.isBrowser) {
      this.loading.set(false);
      return;
    }
    this.destroyRef.onDestroy(() => this.stop());
    this.refresh();
  }

  register(tournament: Tournament): void {
    this.run(this.api.register(tournament.id), board => this.apply(board));
  }

  unregister(tournament: Tournament): void {
    this.run(this.api.unregister(tournament.id), board => this.apply(board));
  }

  ready(): void {
    const match = this.myMatch();
    if (!match) return;
    this.run(this.api.ready(match.id), ready => {
      if (ready.matchId) {
        void this.router.navigate(['/duelo', ready.matchId]);
      } else {
        this.refresh();
      }
    });
  }

  isWinner(match: TournamentMatch, player: TournamentPlayer | null): boolean {
    return !!player && match.winnerId === player.userId;
  }

  isMe(player: { userId: string } | null): boolean {
    return !!player && player.userId === this.myId();
  }

  resultLabel(match: TournamentMatch): string | null {
    switch (match.result) {
      case 'Bye':
        return 'Bye';
      case 'WalkOver':
        return 'W.O.';
      case 'NoShow':
        return 'Ninguém avançou';
      case 'Pending':
        return match.matchId ? 'Duelo em andamento' : null;
      default:
        return null;
    }
  }

  placeLabel(place: number): string {
    return place === 1 ? '1º' : place === 2 ? '2º' : 'Semifinal';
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
    this.timer = setTimeout(() => this.refresh(), delay);
  }

  private stop(): void {
    if (this.timer !== null) {
      clearTimeout(this.timer);
      this.timer = null;
    }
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
