import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { FriendProfileDialog } from './friend-profile-dialog';
import { FriendProfileDto } from '../../../core/api/api.models';

const PROFILE: FriendProfileDto = {
  profile: {
    userId: 'u2', displayName: 'NoiteDev', bio: 'Vampiro do front.', skin: 'monstro-1',
    league: { league: 'Safira', division: 2, placementDone: true, ratingVisible: true, unlockedModes: ['Fit', 'Fix'], canJoinTournaments: true },
    guildTag: 'OPV', ratings: { fit: 790, fix: 610, style: 500, overall: 633 }, wins: 30, losses: 10, questsSolved: 120,
    streak: { current: 9, best: 20 }, master: null, masterSince: '2026-11-01T00:00:00Z', pet: null, createdAt: '2026-11-01T00:00:00Z'
  },
  guildName: 'Ordem do PR', presence: 'Online', where: 'Na Taberna · JavaScript', lastSeenAt: null,
  friendsSince: '2026-12-02T12:00:00Z', winRate: 0.75, headToHead: { myWins: 1, theirWins: 3 }
};

describe('FriendProfileDialog', () => {
  it('shows the friend data, the head-to-head and confirms before removing', () => {
    TestBed.configureTestingModule({ imports: [FriendProfileDialog] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FriendProfileDialog);
    fixture.componentRef.setInput('userId', 'u2');
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/players/u2/profile')).flush(PROFILE);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('.info__name')!.textContent).toContain('NoiteDev');
    expect(el.querySelector('.info__tag')!.textContent).toContain('[OPV]');
    expect(el.querySelector('.info__where')!.textContent).toContain('Na Taberna · JavaScript · Amigos desde 02/12/2026');
    expect(Array.from(el.querySelectorAll('.num strong')).map(n => n.textContent!.trim())).toEqual(['30', '75%', '9', '120']);
    expect(el.querySelector('.h2h__score')!.textContent!.replace(/\s+/g, ' ').trim()).toBe('1 × 3');

    let removed = false;
    fixture.componentInstance.remove.subscribe(() => (removed = true));
    Array.from(el.querySelectorAll<HTMLButtonElement>('.link')).find(b => b.textContent!.includes('Remover amizade'))!.click();
    fixture.detectChanges();
    expect(removed).toBe(false);
    Array.from(el.querySelectorAll<HTMLButtonElement>('.link')).find(b => b.textContent!.includes('Sim, remover'))!.click();
    expect(removed).toBe(true);
  });
});
