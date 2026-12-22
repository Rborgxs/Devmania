import { TestBed } from '@angular/core/testing';
import { SkipNotice } from './skip-notice';
import { DuelSession } from '../../../../../../services/duel-session';
import { REALTIME_CHANNEL_FACTORY } from '../../../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../../../testing/fake-realtime-channel';
import { OPPONENT, duelState } from '../../../../../../testing/duel-state';

describe('SkipNotice', () => {
  it('shows the opponent skip request as a strip, not a modal, and answers it', async () => {
    const channel = new FakeRealtimeChannel()
      .respond('JoinMatch', () => duelState({ skipRequest: { requestedBy: OPPONENT, expiresAt: new Date(Date.now() + 12_000).toISOString() } }))
      .respond('AnswerSkip', () => undefined);
    TestBed.configureTestingModule({
      imports: [SkipNotice],
      providers: [DuelSession, { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    const fixture = TestBed.createComponent(SkipNotice);
    const session = fixture.debugElement.injector.get(DuelSession);
    await session.connect('match-1');
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const strip = el.querySelector('.skip')!;
    expect(strip.getAttribute('role')).toBe('status');
    expect(el.querySelector('[aria-modal]')).toBeNull();
    expect(strip.textContent).toContain('pediu para pular');
    expect(el.querySelector('.skip__time')!.textContent).toMatch(/1[12]s/);

    (el.querySelector('.skip__btn--yes') as HTMLButtonElement).click();
    await fixture.whenStable();
    expect(channel.calls('AnswerSkip')[0].args).toEqual(['match-1', true]);
    session.ngOnDestroy();
  });
});
