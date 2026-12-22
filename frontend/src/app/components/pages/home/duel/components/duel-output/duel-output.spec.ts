import { TestBed } from '@angular/core/testing';
import { DuelOutput } from './duel-output';
import { DuelSession } from '../../../../../../services/duel-session';
import { REALTIME_CHANNEL_FACTORY } from '../../../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../../../testing/fake-realtime-channel';
import { ME, duelState } from '../../../../../../testing/duel-state';

describe('DuelOutput', () => {
  let channel: FakeRealtimeChannel;

  async function setup(stateOverrides = {}) {
    channel = new FakeRealtimeChannel().respond('JoinMatch', () => duelState(stateOverrides));
    TestBed.configureTestingModule({
      imports: [DuelOutput],
      providers: [DuelSession, { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    const fixture = TestBed.createComponent(DuelOutput);
    const session = fixture.debugElement.injector.get(DuelSession);
    await session.connect('match-1');
    fixture.detectChanges();
    const button = (cls: string) => fixture.nativeElement.querySelector(cls) as HTMLButtonElement;
    return { fixture, session, button };
  }

  afterEach(() => TestBed.inject(DuelSession, null)?.ngOnDestroy());

  it('Pular is locked before 30 s of round and after the 2 skips are used', async () => {
    const early = await setup({ roundStartedAt: new Date(Date.now() - 10_000).toISOString() });
    expect(early.button('.action--skip').disabled).toBe(true);
    expect(early.button('.action--skip').textContent).toContain('Pular (00:20)');
    early.session.ngOnDestroy();
    TestBed.resetTestingModule();

    const used = await setup({ players: [{ ...duelState().players[0], skipsLeft: 0 }, duelState().players[1]] });
    expect(used.button('.action--skip').disabled).toBe(true);
    used.session.ngOnDestroy();
    TestBed.resetTestingModule();

    const ready = await setup();
    expect(ready.button('.action--skip').disabled).toBe(false);
    ready.session.ngOnDestroy();
  });

  it('Pular and Desistir ask for confirmation instead of acting right away', async () => {
    const { fixture, button, session } = await setup();
    let skip = 0;
    let forfeit = 0;
    fixture.componentInstance.skipRequested.subscribe(() => skip++);
    fixture.componentInstance.forfeitRequested.subscribe(() => forfeit++);
    button('.action--skip').click();
    button('.action--forfeit').click();
    expect([skip, forfeit]).toEqual([1, 1]);
    expect(channel.calls('RequestSkip')).toEqual([]);
    expect(channel.calls('Forfeit')).toEqual([]);
    session.ngOnDestroy();
  });

  it('shows "aguardando" while my skip request waits for the opponent', async () => {
    const { fixture, button, session } = await setup({ skipRequest: { requestedBy: ME, expiresAt: new Date(Date.now() + 12_000).toISOString() } });
    fixture.detectChanges();
    expect(button('.action--skip').textContent).toContain('Aguardando');
    session.ngOnDestroy();
  });

  it('Enviar stays disabled until Testar passes, and again when the code changes', async () => {
    const { fixture, session, button } = await setup();
    expect(button('.action--submit').disabled).toBe(true);
    expect(button('.action--submit').title).toBe('Rode Testar e passe nos testes públicos.');

    channel.respond('Test', () => ({ passed: true, compileError: false, message: '3/3', passedTests: 3, totalTests: 3, tests: [] }));
    await session.test();
    fixture.detectChanges();
    expect(button('.action--submit').disabled).toBe(false);
    expect(button('.action--submit').hasAttribute('title')).toBe(false);

    session.updateCode(session.code() + '\n// mexi');
    fixture.detectChanges();
    expect(button('.action--submit').disabled).toBe(true);
    expect(button('.action--submit').title).toBe('O código mudou desde o último teste.');
    session.ngOnDestroy();
  });

  it('Testar runs the public tests through the hub and shows them in the Output', async () => {
    const { fixture, session } = await setup();
    channel.respond('Test', () => ({
      passed: true, compileError: false, message: '3/3', passedTests: 3, totalTests: 3,
      tests: [{ order: 1, hidden: false, passed: true, error: 'None', message: null, timeMs: 1, inputJson: '[[3,9,2,9]]', expectedJson: '1', actualJson: '1', logs: [] }]
    }));
    (fixture.nativeElement.querySelector('.action--big') as HTMLButtonElement).click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(channel.calls('Test')[0].args[0]).toBe('match-1');
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Executando testes públicos');
    expect(text).toContain('✔ Teste 1 · [3,9,2,9] → 1');
    expect(text).toContain('Envie para rodar os testes ocultos.');
    session.ngOnDestroy();
  });
});
