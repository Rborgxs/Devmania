import { TestBed } from '@angular/core/testing';
import { DuelHeader } from './duel-header';
import { DuelSession } from '../../../../../../services/duel-session';
import { OPPONENT, duelState } from '../../../../../../testing/duel-state';

describe('DuelHeader', () => {
  function setup(stateOverrides = {}) {
    TestBed.configureTestingModule({ imports: [DuelHeader], providers: [DuelSession] });
    const fixture = TestBed.createComponent(DuelHeader);
    const session = fixture.debugElement.injector.get(DuelSession);
    session.applyState(duelState(stateOverrides));
    fixture.detectChanges();
    return { fixture, session };
  }

  it('shows both sides, the round and the clock, with won rounds in gold', () => {
    const { fixture, session } = setup();
    session.players.update(list => list.map(p => (p.userId === OPPONENT ? p : { ...p, roundsWon: 1 })));
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('VOCÊ');
    expect(text).toContain('ByteCavaleiro');
    expect(text).toContain('OrcDoBackend');
    expect(text).toContain('SAFIRA');
    expect(text).toContain('812');
    expect(text).toContain('RODADA 2');
    expect(fixture.nativeElement.querySelectorAll('.side--me .pip--won').length).toBe(1);
    expect(fixture.nativeElement.querySelector('.timer--urgent')).toBeNull();
  });

  it('the clock turns red in the last minute', () => {
    const { fixture, session } = setup();
    session.roundDeadline.set(session.serverNowMs() + 45_000);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.timer--urgent')).not.toBeNull();
  });

  it('hides the rating below Safira', () => {
    const { fixture } = setup({ players: [
      { ...duelState().players[0], league: 'Madeira', rating: null },
      duelState().players[1]
    ] });
    const me = fixture.nativeElement.querySelector('.side--me') as HTMLElement;
    expect(me.textContent).toContain('MADEIRA');
    expect(me.querySelector('.side__rating')).toBeNull();
  });

  it('shows the opponent chat message as a speech bubble for a few seconds', () => {
    const { fixture, session } = setup();
    session.chat.set([{ fromUserId: OPPONENT, displayName: 'OrcDoBackend', text: 'bom duelo!', at: new Date(session.serverNowMs()).toISOString() }]);
    fixture.detectChanges();
    expect((fixture.nativeElement.querySelector('.bubble') as HTMLElement).textContent).toContain('bom duelo!');

    session.nowMs.set(session.nowMs() + 6000);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.bubble')).toBeNull();
  });

  it('in Style, a single pip per side: one round decides (a tie goes to another round)', () => {
    const { fixture } = setup({ mode: 'Style' });
    expect(fixture.nativeElement.querySelectorAll('.side--me .pip').length).toBe(1);
    expect(fixture.nativeElement.querySelectorAll('.side--opponent .pip').length).toBe(1);
  });
});
