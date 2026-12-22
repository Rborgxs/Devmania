import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { IncomingChallenge } from './incoming-challenge';
import { SocialRealtime } from '../../../services/social-realtime';

describe('IncomingChallenge', () => {
  it('shows a friend challenge with the countdown and accepts it, opening the duel', () => {
    TestBed.configureTestingModule({ imports: [IncomingChallenge] });
    const http = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const social = TestBed.inject(SocialRealtime);
    social.incoming.set([{ id: 'c1', fromUserId: 'u2', fromName: 'NoiteDev', toUserId: 'u1', toName: 'Byte', mode: 'Fit', expiresAt: new Date(Date.now() + 90_000).toISOString(), kind: 'Friend' }]);

    const fixture = TestBed.createComponent(IncomingChallenge);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.toast__title')!.textContent).toContain('NoiteDev te desafiou (Fit)');
    expect(el.querySelector('.toast__time')!.textContent).toMatch(/^1:(2|3)\d$/);

    (el.querySelector('.px-btn--green') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/friends/duels/c1/accept')).flush({ challengeId: 'c1', matchId: 'm9' });
    expect(navigate).toHaveBeenCalledWith(['/duelo', 'm9']);
    expect(social.incoming()).toEqual([]);
  });

  it('declines and removes the toast', () => {
    TestBed.configureTestingModule({ imports: [IncomingChallenge] });
    const http = TestBed.inject(HttpTestingController);
    const social = TestBed.inject(SocialRealtime);
    social.incoming.set([{ id: 'c2', fromUserId: 'u2', fromName: 'NoiteDev', toUserId: 'u1', toName: 'Byte', mode: 'Fit', expiresAt: new Date(Date.now() + 90_000).toISOString(), kind: 'Friend' }]);
    const fixture = TestBed.createComponent(IncomingChallenge);
    fixture.detectChanges();
    (fixture.nativeElement.querySelectorAll('.px-btn')[1] as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/friends/duels/c2/decline')).flush(null);
    expect(social.incoming()).toEqual([]);
  });
});
