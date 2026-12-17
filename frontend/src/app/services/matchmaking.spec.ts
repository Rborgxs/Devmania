import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { MatchmakingService, matchmakingWindow } from './matchmaking';
import { REALTIME_CHANNEL_FACTORY } from '../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../testing/fake-realtime-channel';

describe('matchmakingWindow', () => {
  it('abre a faixa a cada minuto: ±50, ±100, ±200, ±250 e depois +50', () => {
    expect(matchmakingWindow(0)).toBe(50);
    expect(matchmakingWindow(59)).toBe(50);
    expect(matchmakingWindow(60)).toBe(100);
    expect(matchmakingWindow(120)).toBe(200);
    expect(matchmakingWindow(180)).toBe(250);
    expect(matchmakingWindow(240)).toBe(300);
    expect(matchmakingWindow(300)).toBe(350);
  });
});

describe('MatchmakingService', () => {
  let channel: FakeRealtimeChannel;
  let service: MatchmakingService;

  beforeEach(() => {
    vi.useFakeTimers();
    channel = new FakeRealtimeChannel();
    TestBed.configureTestingModule({
      providers: [{ provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    service = TestBed.inject(MatchmakingService);
  });

  afterEach(() => vi.useRealTimers());

  it('entra na fila do modo pedido', async () => {
    await service.enter('Fit');

    expect(channel.started).toBe(true);
    expect(channel.calls('EnterQueue')[0].args).toEqual(['Fit']);
    expect(service.searching()).toBe(true);
  });

  it('QueueStatus atualiza a espera e a faixa; o relógio local anda entre dois status', async () => {
    await service.enter('Fit');
    channel.emit('QueueStatus', { mode: 'Fit', rating: 500, waitedSeconds: 55, window: 50, playersInQueue: 3 });

    expect(service.window()).toBe(50);
    expect(service.status()?.playersInQueue).toBe(3);

    vi.advanceTimersByTime(6_000);
    expect(service.waitedSeconds()).toBe(61);
    expect(service.window()).toBe(100);
    expect(service.nextWindow()).toBe(200);
  });

  it('MatchFound fecha a fila e abre a tela do duelo', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await service.enter('Fit');

    channel.emit('MatchFound', { matchId: 'abc', kind: 'Ranked' });
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/duelo', 'abc']));

    expect(service.searching()).toBe(false);
    expect(channel.stopped).toBe(true);
  });

  it('cancelar sai da fila e fecha a conexão', async () => {
    await service.enter('Fit');
    await service.leave();

    expect(channel.calls('LeaveQueue')).toHaveLength(1);
    expect(channel.stopped).toBe(true);
    expect(service.searching()).toBe(false);
  });

  it('mostra o erro do servidor (colocação pendente)', async () => {
    channel.fail('EnterQueue', 'Faça a colocação antes de entrar nos duelos ranqueados.');
    await service.enter('Fit');

    expect(service.searching()).toBe(false);
    expect(service.error()).toBe('Faça a colocação antes de entrar nos duelos ranqueados.');
  });
});
