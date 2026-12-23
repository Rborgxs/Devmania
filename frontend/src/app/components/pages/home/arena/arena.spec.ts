import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { Arena } from './arena';
import { AuthService } from '../../../../services/auth';
import { PlayerMe } from '../../../../core/api/api.models';
import { MyLeagueDto } from '../../../../core/api/league.models';

function me(league: 'Pedra' | 'Safira' | 'Rubi', placementDone = true): PlayerMe {
  const modes = league === 'Pedra' ? ['Fit'] : league === 'Safira' ? ['Fit', 'Fix'] : ['Fit', 'Fix', 'Style'];
  return {
    userId: 'u4', displayName: 'ByteCavaleiro', skin: 'cavaleiro-1', gold: 0, jewels: 0, unreadInbox: 0, master: null,
    league: { league, division: 3, placementDone, ratingVisible: league !== 'Pedra', unlockedModes: modes, canJoinTournaments: true },
    ratings: { fit: 812, fix: 640, style: 500, overall: 651 }, streak: null
  } as unknown as PlayerMe;
}

const GROUP: MyLeagueDto = {
  league: 'Safira', division: 3, metric: 'Bits', weekStartsAt: '', weekEndsAt: '', bits: 812, matchesPlayed: 6, matchesCounted: 6,
  matchesCountedLimit: 20, minimumMatches: 5, inGroup: true, waitingForWeekClose: false, position: 4, zone: 'Promotion',
  groupSize: 30, promotionCount: 6, relegationCount: 5,
  standings: Array.from({ length: 30 }, (_, i) => ({
    position: i + 1, userId: `u${i + 1}`, displayName: i === 3 ? 'ByteCavaleiro' : `Jogador ${i + 1}`, avatarUrl: null,
    bits: 934 - i * 10, matchesCounted: 6, overallRating: null, zone: i < 6 ? 'Promotion' : i >= 25 ? 'Relegation' : 'Stay', isYou: i === 3
  })) as MyLeagueDto['standings']
};

describe('Arena', () => {
  let http: HttpTestingController;

  function open(player: PlayerMe, group: MyLeagueDto = GROUP) {
    TestBed.configureTestingModule({ imports: [Arena] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).setPlayer(player);
    const fixture = TestBed.createComponent(Arena);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/leagues/me/group')).flush(group);
    http.match(r => r.url.endsWith('/tournaments')).forEach(r => r.flush({ season: { key: 's3', theme: 'Torneio do Solstício', description: '', mode: 'Fit' }, live: null, upcoming: null, firstPrize: 50, secondPrize: 25, semifinalPrize: 10 }));
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('shows the overall rating big, each mode, the league crest and the Ranking tab by default', () => {
    const { el } = open(me('Safira'));
    expect(el.querySelector('.overall__value')!.textContent!.trim()).toBe('651');
    expect(el.querySelector('.crest__name')!.textContent!.trim()).toBe('Safira III');
    const selected = el.querySelector('[role="tab"][aria-selected="true"]')!;
    expect(selected.textContent!.trim()).toBe('Ranking');
    expect(el.querySelector('app-arena-ranking')).not.toBeNull();
  });

  it('renders the promotion and relegation zones and highlights my row', () => {
    const { el } = open(me('Safira'));
    const bands = Array.from(el.querySelectorAll('.band')).map(b => b.getAttribute('data-zone'));
    expect(bands).toEqual(['promotion', 'relegation']);
    const mine = el.querySelector('.row--me')!;
    expect(mine.textContent).toContain('ByteCavaleiro (você)');
    expect(mine.getAttribute('data-zone')).toBe('promotion');
    expect(el.querySelectorAll('.row[data-zone="relegation"]').length).toBe(3);
  });

  it('asks for 5 matches when out of the group', () => {
    const { el } = open(me('Safira'), { ...GROUP, inGroup: false, standings: [] });
    expect(el.querySelector('.empty')!.textContent).toContain('Jogue 5 partidas nesta semana para entrar no grupo');
  });

  it('switches to the Friends tab', () => {
    const { fixture, el } = open(me('Safira'));
    (el.querySelector('[data-tab="friends"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    http.match(r => r.url.endsWith('/friends')).forEach(r => r.flush({ friends: [], incoming: [], outgoing: [] }));
    fixture.detectChanges();
    expect(el.querySelector('[data-tab="friends"]')!.getAttribute('aria-selected')).toBe('true');
    expect(el.querySelector('app-friends-panel')).not.toBeNull();
  });

  it('locks Style before Rubi and keeps Jogar reachable by keyboard on the open modes', () => {
    const { el } = open(me('Safira'));
    const cards = Array.from(el.querySelectorAll('.card:not(.card--event)'));
    const style = cards[2];
    expect(style.classList.contains('card--locked')).toBe(true);
    expect(style.textContent).toContain('Desbloqueia na Rubi');
    expect(style.querySelector('.card__play')).toBeNull();

    const play = cards[0].querySelector('.card__play') as HTMLButtonElement;
    play.focus();
    expect(document.activeElement).toBe(play);
    expect(play.getAttribute('aria-label')).toBe('Jogar Feat');
  });

  it('Jogar without placement goes to /colocacao', () => {
    const { el } = open(me('Pedra', false));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    (el.querySelector('.card__play') as HTMLButtonElement).click();
    expect(navigate).toHaveBeenCalledWith('/colocacao');
  });

  it('with placement, Jogar goes straight to the ranked search (no casual mode)', () => {
    const { fixture, el } = open(me('Safira'));
    (el.querySelector('.card__play') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(el.querySelector('app-duel-search-modal')).not.toBeNull();
    expect(el.textContent).not.toContain('Casual');
  });

  it('shows the player character to the left of the rating levels, and Fit as "Feat"', () => {
    const { el } = open(me('Safira'));
    const body = el.querySelector('.rating__body')!;
    expect(body.firstElementChild!.classList).toContain('rating__hero');
    expect(body.querySelector('.rating__hero app-sheet-preview')).not.toBeNull();
    const labels = Array.from(el.querySelectorAll('.mode__label')).map(l => l.textContent!.trim());
    expect(labels).toEqual(['Feat', 'Fix', 'Style']);
  });

  it('the "rating appears" note lives in the ranking, for Madeira and Pedra groups', () => {
    const { el } = open(me('Pedra'), { ...GROUP, league: 'Pedra' });
    expect(el.querySelector('app-arena-ranking .hint')!.textContent).toContain('O rating aparece no ranking a partir de Safira');
    expect(el.querySelector('.rating__hint')).toBeNull();
  });
});
