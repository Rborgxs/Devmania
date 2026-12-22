import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ChallengeDialog, modeUnlocked } from './challenge-dialog';
import { AuthService } from '../../../services/auth';
import { PlayerMe } from '../../../core/api/api.models';

describe('ChallengeDialog', () => {
  it('knows which modes each league unlocks', () => {
    expect([modeUnlocked('Pedra', 'Fit'), modeUnlocked('Pedra', 'Fix'), modeUnlocked('Safira', 'Fix'), modeUnlocked('Safira', 'Style'), modeUnlocked('Rubi', 'Style')])
      .toEqual([true, false, true, false, true]);
  });

  it('locks a mode not unlocked for both, sends the challenge and waits with a countdown', () => {
    TestBed.configureTestingModule({ imports: [ChallengeDialog] });
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).setPlayer({ userId: 'u1', displayName: 'Byte', skin: 'cavaleiro-1', league: { league: 'Rubi' } } as unknown as PlayerMe);
    const fixture = TestBed.createComponent(ChallengeDialog);
    fixture.componentRef.setInput('target', { userId: 'u2', displayName: 'NoiteDev', league: 'Safira' });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    const modes = Array.from(el.querySelectorAll<HTMLButtonElement>('.mode'));
    expect(modes.map(m => [m.textContent!.trim(), m.disabled])).toEqual([['Feat', false], ['Fix', false], ['Style', true]]);
    expect(modes[0].getAttribute('aria-checked')).toBe('true');
    expect(el.querySelector('.chips')!.textContent).toContain('O convite vale 2 minutos');

    modes[1].click();
    fixture.detectChanges();
    (el.querySelector('.actions__send') as HTMLButtonElement).click();
    const req = http.expectOne(r => r.url.endsWith('/friends/u2/duels'));
    expect(req.request.body).toEqual({ mode: 'Fix' });
    req.flush({ id: 'c1', fromUserId: 'u1', fromName: 'Byte', toUserId: 'u2', toName: 'NoiteDev', mode: 'Fix', expiresAt: new Date(Date.now() + 102_000).toISOString(), kind: 'Friend' });
    return fixture.whenStable().then(() => {
      fixture.detectChanges();
      expect(el.querySelector('.wait__text')!.textContent).toContain('Aguardando NoiteDev');
      expect(el.querySelector('.wait__clock')!.textContent).toMatch(/^1:4\d$/);
    });
  });

  it('for a guild member, sends the challenge through the guild route', () => {
    TestBed.configureTestingModule({ imports: [ChallengeDialog] });
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).setPlayer({ userId: 'u1', displayName: 'Byte', skin: 'cavaleiro-1', league: { league: 'Rubi' } } as unknown as PlayerMe);
    const fixture = TestBed.createComponent(ChallengeDialog);
    fixture.componentRef.setInput('target', { userId: 'u3', displayName: 'PixelPython', league: 'Pedra', kind: 'guild' });
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('.actions__send') as HTMLButtonElement).click();
    const req = http.expectOne(r => r.url.endsWith('/guilds/duels'));
    expect(req.request.body).toEqual({ opponentId: 'u3', mode: 'Fit' });
  });
});
