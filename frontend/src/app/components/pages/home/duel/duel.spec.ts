import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { Duel, FOUND_SCENE_MS } from './duel';
import { REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../testing/fake-realtime-channel';
import { ME, OPPONENT, duelState } from '../../../../testing/duel-state';

@Component({ template: '' })
class ArenaStub {}

describe('Duel', () => {
  let channel: FakeRealtimeChannel;

  beforeEach(() => {
    channel = new FakeRealtimeChannel();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'arena', component: ArenaStub },
          { path: 'duelo', component: Duel },
          { path: 'duelo/:matchId', component: Duel }
        ]),
        { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }
      ]
    });
  });

  it('sem partida na URL, volta para a Arena', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/duelo');
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/arena');
    expect(channel.started).toBe(false);
  });

  it('com a partida na URL, conecta no hub e entra nela', async () => {
    channel.fail('JoinMatch', 'Partida não encontrada.');
    const harness = await RouterTestingHarness.create();
    const duel = await harness.navigateByUrl('/duelo/33333333-3333-3333-3333-333333333333', Duel);
    await harness.fixture.whenStable();

    expect(channel.started).toBe(true);
    expect(channel.calls('JoinMatch').map(c => c.args)).toEqual([['33333333-3333-3333-3333-333333333333']]);
    expect(duel).toBeTruthy();
  });

  it('encontrado (3 s) → partida → resultado', async () => {
    const start = Date.now();
    channel.respond('JoinMatch', () => duelState({
      round: 1,
      roundStartedAt: new Date(start).toISOString(),
      roundDeadline: new Date(start + 10 * 60_000).toISOString(),
      serverTime: new Date(start).toISOString()
    }));
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/duelo/match-1', Duel);
    await harness.fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve, 20));
    harness.fixture.detectChanges();

    const root = harness.routeNativeElement as HTMLElement;
    expect(root.querySelector('.scene')!.getAttribute('data-variant')).toBe('found');

    await new Promise(resolve => setTimeout(resolve, FOUND_SCENE_MS + 50));
    harness.fixture.detectChanges();
    expect(root.querySelector('.scene')).toBeNull();
    expect(root.textContent).toContain('RODADA 1');

    channel.emit('MatchEnded', {
      matchId: 'match-1', result: 'Victory', reason: 'RoundsWon', score: { [ME]: 2, [OPPONENT]: 1 }, gold: 30, goldBalance: 80,
      ratingVisible: true, ratingBefore: 812, ratingAfter: 828, ratingDelta: 16, placement: null, bits: 110, bitsCounted: true,
      opponentId: OPPONENT, opponentRatingDelta: -16
    });
    harness.fixture.detectChanges();
    await harness.fixture.whenStable();
    harness.fixture.detectChanges();
    expect(root.querySelector('.scene')!.getAttribute('data-variant')).toBe('result');
  });
});
