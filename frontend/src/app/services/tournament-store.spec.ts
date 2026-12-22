import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { vi } from 'vitest';
import { FAST_POLL_MS, SLOW_POLL_MS, TournamentStore } from './tournament-store';
import { AuthService } from './auth';
import { PlayerMe } from '../core/api/api.models';
import { Tournament, TournamentBoard } from '../core/api/tournament.models';

const ME = 'u1';

function tournament(extra: Partial<Tournament> = {}): Tournament {
  return {
    id: 't1', fridayDate: '2026-12-25', mode: 'Fit', seasonKey: 's3', status: 'Open',
    registrationClosesAt: '2026-12-25T21:00:00Z', entries: 5, capacity: 8, rounds: [], players: [], matches: [], prizes: [],
    isRegistered: false, canRegister: true, blockedReason: null, myMatchId: null, ...extra
  };
}

function board(live: Tournament | null, upcoming: Tournament | null = null): TournamentBoard {
  return { season: { key: 's3', theme: 'Torneio do Solstício', description: '', mode: 'Fit' }, live, upcoming, firstPrize: 50, secondPrize: 25, semifinalPrize: 10 };
}

function running(startsAt: string, ready = false): Tournament {
  return tournament({
    status: 'Running',
    rounds: [{ round: 1, name: 'Quartas', startsAt, readyDeadline: '2099-01-01T00:00:00Z', endsAt: '2099-01-01T00:00:00Z' }],
    matches: [{
      id: 'm1', round: 1, slot: 1, playerA: { userId: ME, displayName: 'Eu', seed: 1, rating: null },
      playerB: { userId: 'u2', displayName: 'Rival', seed: 8, rating: null }, readyA: ready, readyB: false, matchId: null,
      winnerId: null, result: 'Pending', rematch: false, readyDeadline: '2099-01-01T00:00:00Z'
    }]
  });
}

describe('TournamentStore', () => {
  let http: HttpTestingController;
  let store: TournamentStore;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [TournamentStore] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).setPlayer({ userId: ME } as unknown as PlayerMe);
    store = TestBed.inject(TournamentStore);
  });

  function load(data: TournamentBoard): void {
    store.refresh();
    http.expectOne(r => r.url.endsWith('/tournaments')).flush(data);
  }

  it('derives the card state from the DTO: none, open, registered and blocked', () => {
    load(board(null));
    expect([store.state(), store.stateLabel()]).toEqual(['none', 'Próximo torneio no domingo']);

    load(board(null, tournament()));
    expect(store.state()).toBe('open');
    expect(store.stateLabel()).toContain('5/8 inscritos');
    expect(store.stateLabel()).toMatch(/^Inscrições até \w+ /);

    load(board(null, tournament({ isRegistered: true })));
    expect(store.state()).toBe('registered');

    load(board(null, tournament({ canRegister: false, blockedReason: 'A partir de Safira' })));
    expect([store.state(), store.stateLabel()]).toEqual(['blocked', 'A partir de Safira']);
  });

  it('shows "Sua partida" before the window and "Pronto" inside it, polling every 5 s while pending', () => {
    load(board(running('2099-01-01T00:00:00Z')));
    expect(store.state()).toBe('match');
    expect(store.stateLabel()).toMatch(/^Sua partida: /);
    expect(store.polling()).toBe(FAST_POLL_MS);

    load(board(running('2020-01-01T00:00:00Z')));
    expect(store.state()).toBe('ready');

    store.ready();
    http.expectOne(r => r.url.endsWith('/tournaments/matches/m1/ready')).flush({ tournamentMatchId: 'm1', bothReady: false, matchId: null });
    http.expectOne(r => r.url.endsWith('/tournaments')).flush(board(running('2020-01-01T00:00:00Z', true)));
    expect(store.iAmReady()).toBe(true);
  });

  it('slows down without a pending match and stops polling when the screen goes away', () => {
    vi.useFakeTimers();
    try {
      load(board(null, tournament()));
      expect(store.polling()).toBe(SLOW_POLL_MS);
      load(board(running('2099-01-01T00:00:00Z')));
      expect(store.polling()).toBe(FAST_POLL_MS);

      vi.advanceTimersByTime(FAST_POLL_MS);
      http.expectOne(r => r.url.endsWith('/tournaments')).flush(board(running('2099-01-01T00:00:00Z')));

      TestBed.resetTestingModule(); // destrói o injector: o DestroyRef para o polling
      expect(store.polling()).toBeNull();
      vi.advanceTimersByTime(FAST_POLL_MS * 3);
    } finally {
      vi.useRealTimers();
    }
  });
});
