import { TestBed } from '@angular/core/testing';
import { DuelEditor } from './duel-editor';
import { DuelSession } from '../../../../../../services/duel-session';
import { ME, OPPONENT, duelState } from '../../../../../../testing/duel-state';

describe('DuelEditor', () => {
  function setup() {
    TestBed.configureTestingModule({ imports: [DuelEditor], providers: [DuelSession] });
    const fixture = TestBed.createComponent(DuelEditor);
    const session = fixture.debugElement.injector.get(DuelSession);
    session.applyState(duelState());
    fixture.detectChanges();
    return { fixture, session, status: () => (fixture.nativeElement.querySelector('.editor__opponent') as HTMLElement).textContent!.trim() };
  }

  it('one tab and the opponent progress, never the code', () => {
    const { fixture, session, status } = setup();
    expect(fixture.nativeElement.querySelectorAll('.editor__tab').length).toBe(1);
    expect(status()).toBe('Oponente: —');

    session.onOpponentProgress({ playerId: OPPONENT, passed: 1, total: 3 });
    fixture.detectChanges();
    expect(status()).toBe('Oponente: 1/3 testes');

    // O meu próprio progresso não aparece como o do oponente.
    session.onOpponentProgress({ playerId: ME, passed: 3, total: 3 });
    fixture.detectChanges();
    expect(status()).toBe('Oponente: 1/3 testes');
  });
});
