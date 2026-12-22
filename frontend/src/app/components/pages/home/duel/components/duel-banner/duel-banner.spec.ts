import { TestBed } from '@angular/core/testing';
import { DuelBanner, BANNER_MS } from './duel-banner';
import { DuelSession } from '../../../../../../services/duel-session';
import { REALTIME_CHANNEL_FACTORY } from '../../../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../../../testing/fake-realtime-channel';
import { ME, OPPONENT, duelState } from '../../../../../../testing/duel-state';

describe('DuelBanner', () => {
  async function setup() {
    const channel = new FakeRealtimeChannel().respond('JoinMatch', () => duelState());
    TestBed.configureTestingModule({
      imports: [DuelBanner],
      providers: [DuelSession, { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    const fixture = TestBed.createComponent(DuelBanner);
    const session = fixture.debugElement.injector.get(DuelSession);
    await session.connect('match-1');
    fixture.detectChanges();
    return { fixture, session, channel, el: fixture.nativeElement as HTMLElement };
  }

  afterEach(() => vi.useRealTimers());

  it('shows "Rodada vencida" with the series score for about 2 s', async () => {
    const { fixture, session, channel, el } = await setup();
    vi.useFakeTimers();
    channel.emit('RoundWon', { round: 1, winnerId: ME, score: { [ME]: 1, [OPPONENT]: 0 } });
    fixture.detectChanges();
    expect(el.querySelector('.banner')!.getAttribute('data-kind')).toBe('won');
    expect(el.querySelector('.banner__title')!.textContent).toContain('Rodada vencida!');
    expect(el.querySelector('.banner__subtitle')!.textContent).toContain('1 × 0');
    expect(el.querySelectorAll('.rpg-star').length).toBe(1);

    vi.advanceTimersByTime(BANNER_MS + 10);
    fixture.detectChanges();
    expect(el.querySelector('.banner')).toBeNull();
    session.ngOnDestroy();
  });

  it('shows "Rodada perdida" with the X, and the forfeit of the opponent', async () => {
    const { fixture, session, channel, el } = await setup();
    channel.emit('RoundWon', { round: 1, winnerId: OPPONENT, score: { [ME]: 0, [OPPONENT]: 1 } });
    fixture.detectChanges();
    expect(el.querySelector('.banner__title')!.textContent).toContain('Rodada perdida');
    expect(el.querySelector('.rpg-x')).not.toBeNull();

    channel.emit('MatchEnded', {
      matchId: 'match-1', result: 'Victory', reason: 'Forfeit', score: { [ME]: 0, [OPPONENT]: 1 }, gold: 30, goldBalance: 100,
      ratingVisible: false, ratingBefore: null, ratingAfter: null, ratingDelta: null, placement: null, bits: 0, bitsCounted: false
    });
    fixture.detectChanges();
    expect(el.querySelector('.banner')!.getAttribute('data-kind')).toBe('forfeit-win');
    expect(el.querySelector('.banner__title')!.textContent).toContain('desistiu');
    session.ngOnDestroy();
  });
});
