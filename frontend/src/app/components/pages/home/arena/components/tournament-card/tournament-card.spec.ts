import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { FAST_POLL_MS, TournamentCard } from './tournament-card';
import { AuthService } from '../../../../../../services/auth';
import { PlayerMe } from '../../../../../../core/api/api.models';
import { Tournament, TournamentBoard, TournamentMatch } from '../../../../../../core/api/tournament.models';

const ME = 'u1';
const hour = 3600_000;

function tournament(overrides: Partial<Tournament> = {}): Tournament {
  return {
    id: 't1',
    fridayDate: '2027-01-08',
    mode: 'Fit',
    seasonKey: '2027-01',
    status: 'Open',
    registrationClosesAt: new Date(Date.now() + 24 * hour).toISOString(),
    entries: 3,
    capacity: 8,
    rounds: [1, 2, 3].map(round => ({
      round,
      name: ['Quartas', 'Semifinal', 'Final'][round - 1],
      startsAt: new Date(Date.now() - hour / 2 + (round - 1) * 24 * hour).toISOString(),
      readyDeadline: new Date(Date.now() + hour / 2 + (round - 1) * 24 * hour).toISOString(),
      endsAt: new Date(Date.now() + 2.5 * hour + (round - 1) * 24 * hour).toISOString()
    })),
    players: [],
    matches: [],
    prizes: [],
    isRegistered: false,
    canRegister: true,
    blockedReason: null,
    myMatchId: null,
    ...overrides
  };
}

function match(overrides: Partial<TournamentMatch>): TournamentMatch {
  return {
    id: 'm',
    round: 1,
    slot: 0,
    playerA: null,
    playerB: null,
    readyA: false,
    readyB: false,
    matchId: null,
    winnerId: null,
    result: 'Pending',
    rematch: false,
    readyDeadline: new Date(Date.now() + hour / 2).toISOString(),
    ...overrides
  };
}

const player = (userId: string, displayName: string, seed: number) => ({ userId, displayName, seed, rating: 500 });

function board(overrides: Partial<TournamentBoard> = {}): TournamentBoard {
  return {
    season: { key: '2027-01', theme: 'Despertar do Gelo', description: 'O reino acorda.', mode: 'Fit' },
    live: null,
    upcoming: tournament(),
    firstPrize: 50,
    secondPrize: 25,
    semifinalPrize: 10,
    ...overrides
  };
}

function running(myMatch: Partial<TournamentMatch> = {}): Tournament {
  return tournament({
    status: 'Running',
    canRegister: false,
    matches: [
      match({ id: 'q0', slot: 0, playerA: player(ME, 'Eu', 1), playerB: player('u8', 'Oito', 8), ...myMatch }),
      match({ id: 'q1', slot: 1, playerA: player('u4', 'Quatro', 4), playerB: null, result: 'Bye', winnerId: 'u4' }),
      match({ id: 's0', round: 2, slot: 0 }),
      match({ id: 'f0', round: 3, slot: 0 })
    ]
  });
}

describe('TournamentCard', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [TournamentCard],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).player.set({ userId: ME } as PlayerMe);
  });

  afterEach(() => vi.useRealTimers());

  function open(data: TournamentBoard) {
    const fixture = TestBed.createComponent(TournamentCard);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/tournaments')).flush(data);
    fixture.detectChanges();
    return fixture;
  }

  it('shows the season and registers in the upcoming tournament', () => {
    const fixture = open(board());
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Despertar do Gelo');
    expect(text).toContain('3/8 inscritos');

    fixture.componentInstance.register(fixture.componentInstance.upcoming()!);
    const request = http.expectOne(r => r.url.endsWith('/tournaments/t1/entry'));
    expect(request.request.method).toBe('POST');
    request.flush(board({ upcoming: tournament({ isRegistered: true, canRegister: false, entries: 4 }) }));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Você está inscrito.');
    fixture.destroy();
  });

  it('explains why the player cannot register', () => {
    const fixture = open(board({ upcoming: tournament({ canRegister: false, blockedReason: 'Torneios são a partir da liga Safira.' }) }));
    expect(fixture.nativeElement.textContent).toContain('a partir da liga Safira');
    expect(fixture.nativeElement.querySelector('.tournament__button')).toBeNull();
    fixture.destroy();
  });

  it('draws the bracket with byes and offers Ready inside the window', () => {
    const fixture = open(board({ upcoming: null, live: running() }));
    const card = fixture.componentInstance;

    expect(card.bracket().map(r => r.matches.length)).toEqual([2, 1, 1]);
    expect(card.opponent()?.displayName).toBe('Oito');
    expect(card.readyOpen()).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Bye');

    card.ready();
    http.expectOne(r => r.url.endsWith('/tournaments/matches/q0/ready')).flush({ tournamentMatchId: 'q0', bothReady: false, matchId: null });
    http.expectOne(r => r.url.endsWith('/tournaments')).flush(board({ upcoming: null, live: running({ readyA: true }) }));
    fixture.detectChanges();

    expect(card.iAmReady()).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Esperando o adversário');
    fixture.destroy();
  });

  it('enters the duel when both are ready', () => {
    const fixture = open(board({ upcoming: null, live: running() }));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    fixture.componentInstance.ready();
    http.expectOne(r => r.url.endsWith('/ready')).flush({ tournamentMatchId: 'q0', bothReady: true, matchId: 'duel-1' });

    expect(navigate).toHaveBeenCalledWith(['/duelo', 'duel-1']);
    fixture.destroy();
  });

  it('polls every 5 seconds while waiting for Ready and follows the duel when it starts', () => {
    vi.useFakeTimers();
    const fixture = open(board({ upcoming: null, live: running({ readyA: true }) }));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    vi.advanceTimersByTime(FAST_POLL_MS);
    http.expectOne(r => r.url.endsWith('/tournaments')).flush(board({ upcoming: null, live: { ...running({ readyA: true, readyB: true, matchId: 'duel-2' }), myMatchId: 'duel-2' } }));

    expect(navigate).toHaveBeenCalledWith(['/duelo', 'duel-2']);
    vi.advanceTimersByTime(FAST_POLL_MS * 3);
    http.expectNone(r => r.url.endsWith('/tournaments'));
    fixture.destroy();
  });

  it('lists the prizes of a finished tournament', () => {
    const finished = tournament({
      status: 'Finished',
      canRegister: false,
      prizes: [
        { userId: ME, displayName: 'Eu', place: 1, amount: 50 },
        { userId: 'u8', displayName: 'Oito', place: 2, amount: 25 }
      ]
    });
    const fixture = open(board({ upcoming: null, live: finished }));
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('1º · Eu · 💎 50');
    expect(text).toContain('2º · Oito · 💎 25');
    fixture.destroy();
  });
});
