import { TestBed } from '@angular/core/testing';
import { DuelSfx, soundFor } from './duel-sfx';
import { DuelSession } from '../../../../services/duel-session';
import { SfxService } from '../../../../services/sfx';
import { REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../testing/fake-realtime-channel';
import { ME, OPPONENT, duelState } from '../../../../testing/duel-state';

describe('DuelSfx', () => {
  async function setup() {
    const channel = new FakeRealtimeChannel()
      .respond('JoinMatch', () => duelState())
      .respond('Test', () => ({ passed: true, compileError: false, message: null, passedTests: 3, totalTests: 3, tests: [] }));
    TestBed.configureTestingModule({
      providers: [DuelSession, DuelSfx, { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    const play = vi.spyOn(TestBed.inject(SfxService), 'play').mockImplementation(() => undefined);
    const session = TestBed.inject(DuelSession);
    TestBed.inject(DuelSfx);
    await session.connect('match-1');
    TestBed.tick();
    play.mockClear();
    const played = () => play.mock.calls.map(c => c[0]);
    return { session, channel, play, played };
  }

  it('maps the match events to sounds', () => {
    expect(soundFor({ type: 'clash', round: 2 })).toBe('round-start');
    expect(soundFor({ type: 'roundResult', round: 1, youWon: true })).toBe('round-won');
    expect(soundFor({ type: 'roundResult', round: 1, youWon: false })).toBe('round-lost');
    expect(soundFor({ type: 'problemSwap', reason: 'Skipped' })).toBe('skip');
    expect(soundFor({ type: 'problemSwap', reason: 'TimeUp' })).toBeNull();
    expect(soundFor({ type: 'matchEnd', reason: 'RoundsWon', result: 'Victory' })).toBe('victory');
    expect(soundFor({ type: 'matchEnd', reason: 'Forfeit', result: 'Defeat' })).toBe('defeat');
    expect(soundFor({ type: 'matchEnd', reason: 'Annulled', result: 'Annulled' })).toBeNull();
  });

  it('plays the round won sound from the hub event', async () => {
    const { session, channel, played } = await setup();
    channel.emit('RoundWon', { round: 1, winnerId: ME, score: { [ME]: 1, [OPPONENT]: 0 } });
    expect(played()).toContain('round-won');
    session.ngOnDestroy();
  });

  it('plays test-pass after Testar and submit when the code goes to the queue', async () => {
    const { session, played } = await setup();
    await session.test();
    TestBed.tick();
    expect(played()).toEqual(['test-pass']);
    await session.submit();
    TestBed.tick();
    expect(played()).toEqual(['test-pass', 'submit']);
    session.ngOnDestroy();
  });

  it('ticks once per second only in the last 10 seconds', async () => {
    const { session, played } = await setup();
    const base = session.nowMs();
    session.roundDeadline.set(session.serverNowMs() + 10_500);
    TestBed.tick();
    session.nowMs.set(base + 1000);
    TestBed.tick();
    session.nowMs.set(base + 1200);
    TestBed.tick();
    session.nowMs.set(base + 2000);
    TestBed.tick();
    expect(played().filter(n => n === 'tick')).toHaveLength(2);
    session.ngOnDestroy();
  });

  it('plays chat only for a fresh message from the opponent, and skip when asked to answer', async () => {
    const { session, channel, played } = await setup();
    channel.emit('ChatMessage', { fromUserId: ME, displayName: 'Eu', text: 'oi', at: new Date().toISOString() });
    TestBed.tick();
    channel.emit('ChatMessage', { fromUserId: OPPONENT, displayName: 'Orc', text: 'gg', at: new Date().toISOString() });
    TestBed.tick();
    channel.emit('SkipRequested', { requestedBy: OPPONENT, expiresAt: new Date(Date.now() + 15_000).toISOString() });
    TestBed.tick();
    expect(played()).toEqual(['chat', 'skip']);
    session.ngOnDestroy();
  });
});
