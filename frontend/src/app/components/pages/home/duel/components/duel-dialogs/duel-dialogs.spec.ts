import { vi } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { DuelDialogs } from './duel-dialogs';
import { DuelSession } from '../../../../../../services/duel-session';
import { duelState } from '../../../../../../testing/duel-state';

describe('DuelDialogs', () => {
  function setup(inputs: { skipOpen?: boolean; forfeitOpen?: boolean }) {
    TestBed.configureTestingModule({ imports: [DuelDialogs], providers: [DuelSession] });
    const fixture = TestBed.createComponent(DuelDialogs);
    const session = fixture.debugElement.injector.get(DuelSession);
    session.applyState(duelState());
    const requestSkip = vi.spyOn(session, 'requestSkip').mockResolvedValue();
    const forfeit = vi.spyOn(session, 'forfeit').mockResolvedValue();
    fixture.componentRef.setInput('skipOpen', inputs.skipOpen ?? false);
    fixture.componentRef.setInput('forfeitOpen', inputs.forfeitOpen ?? false);
    fixture.detectChanges();
    const buttons = () => [...fixture.nativeElement.querySelectorAll('.duel-dialog__btn')] as HTMLButtonElement[];
    return { fixture, requestSkip, forfeit, buttons };
  }

  it('skip: cancel does nothing; confirm asks the server', () => {
    const { requestSkip, buttons } = setup({ skipOpen: true });
    expect(buttons().map(b => b.textContent!.trim())).toEqual(['Cancelar', 'Pedir']);
    buttons()[0].click();
    expect(requestSkip).not.toHaveBeenCalled();
    buttons()[1].click();
    expect(requestSkip).toHaveBeenCalledTimes(1);
  });

  it('forfeit: only after the confirmation', () => {
    const { forfeit, buttons } = setup({ forfeitOpen: true });
    buttons()[0].click();
    expect(forfeit).not.toHaveBeenCalled();
    buttons()[1].click();
    expect(forfeit).toHaveBeenCalledTimes(1);
  });
});
