import { TestBed } from '@angular/core/testing';
import { DuelSearchModal } from './duel-search-modal';
import { REALTIME_CHANNEL_FACTORY } from '../../../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../../../testing/fake-realtime-channel';

describe('DuelSearchModal', () => {
  it('searching: the scene without text, the waiting time and × to cancel', async () => {
    const channel = new FakeRealtimeChannel();
    TestBed.configureTestingModule({
      imports: [DuelSearchModal],
      providers: [{ provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    const fixture = TestBed.createComponent(DuelSearchModal);
    let cancelled = 0;
    fixture.componentInstance.cancel.subscribe(() => cancelled++);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.scene')!.getAttribute('data-variant')).toBe('searching');
    expect(el.querySelector('.silhouette__mark')!.textContent).toBe('?');
    expect(el.querySelector('.plaque')!.textContent).toContain('00:00');
    expect(channel.calls('EnterQueue').length).toBe(1);

    (el.querySelector('[aria-label="Cancelar a busca"]') as HTMLButtonElement).click();
    await fixture.whenStable();
    expect(channel.calls('LeaveQueue').length).toBe(1);
    expect(cancelled).toBe(1);
  });
});
