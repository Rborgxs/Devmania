import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { Duel } from './duel';
import { REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../testing/fake-realtime-channel';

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
});
