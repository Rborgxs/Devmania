import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { IncomingChallenge } from './incoming-challenge';
import { SocialRealtime } from '../../../services/social-realtime';
import { REALTIME_CHANNEL_FACTORY } from '../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../testing/fake-realtime-channel';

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
    expect(el.querySelector('.toast__title')!.textContent).toContain('NoiteDev te desafiou no Feat');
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

  it('a guild member challenge arrives through the hub, shows in the corner and is accepted through the guild API', () => {
    const channel = new FakeRealtimeChannel();
    TestBed.configureTestingModule({ imports: [IncomingChallenge], providers: [{ provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }] });
    const http = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const social = TestBed.inject(SocialRealtime);
    social.connect('u1');
    const expiresAt = new Date(Date.now() + 120_000).toISOString();
    channel.emit('DuelChallenged', { id: 'g1', fromUserId: 'u3', fromName: 'PixelPython', toUserId: 'u1', toName: 'Byte', mode: 'Fix', expiresAt, kind: 'Guild' });
    channel.emit('DuelChallenged', { id: 'g2', fromUserId: 'u3', fromName: 'PixelPython', toUserId: 'u9', toName: 'Outro', mode: 'Fix', expiresAt, kind: 'Guild' });

    const fixture = TestBed.createComponent(IncomingChallenge);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('.toast__title').length).toBe(1);
    expect(el.querySelector('.toast__title')!.textContent).toContain('PixelPython te desafiou no Fix');

    (el.querySelector('.px-btn--green') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/guilds/duels/g1/accept')).flush({ challengeId: 'g1', matchId: 'm7' });
    expect(navigate).toHaveBeenCalledWith(['/duelo', 'm7']);
    social.disconnect();
  });

  it('declining a guild challenge goes to the guild API', () => {
    TestBed.configureTestingModule({ imports: [IncomingChallenge] });
    const http = TestBed.inject(HttpTestingController);
    const social = TestBed.inject(SocialRealtime);
    social.incoming.set([{ id: 'g3', fromUserId: 'u3', fromName: 'PixelPython', toUserId: 'u1', toName: 'Byte', mode: 'Fit', expiresAt: new Date(Date.now() + 90_000).toISOString(), kind: 'Guild' }]);
    const fixture = TestBed.createComponent(IncomingChallenge);
    fixture.detectChanges();
    (fixture.nativeElement.querySelectorAll('.px-btn')[1] as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/guilds/duels/g3/decline')).flush(null);
  });
});
