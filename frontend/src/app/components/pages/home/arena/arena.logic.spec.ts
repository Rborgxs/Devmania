import { LeagueStandingDto, MyLeagueDto } from '../../../../core/api/league.models';
import { MODE_CARDS, rankingItems } from './arena.logic';
import { BANNER_SCENES } from './components/mode-banner/mode-banner.scenes';

function group(size: number, me: number, promotion = 6, relegation = 5): MyLeagueDto {
  const standings: LeagueStandingDto[] = Array.from({ length: size }, (_, i) => ({
    position: i + 1, userId: `u${i + 1}`, displayName: `Jogador ${i + 1}`, avatarUrl: null, bits: 1000 - i * 10,
    matchesCounted: 5, overallRating: null, zone: 'Stay', isYou: i + 1 === me
  }));
  return {
    league: 'Safira', division: 3, metric: 'Bits', weekStartsAt: '', weekEndsAt: '', bits: 0, matchesPlayed: 5, matchesCounted: 5,
    matchesCountedLimit: 20, minimumMatches: 5, inGroup: true, waitingForWeekClose: false, position: me, zone: 'Stay',
    groupSize: size, promotionCount: promotion, relegationCount: relegation, standings
  };
}

describe('rankingItems', () => {
  it('shows the promotion zone, me in the middle with my neighbours, gaps and the relegation zone', () => {
    const items = rankingItems(group(30, 15), 6, 3);
    const summary = items.map(i => (i.kind === 'row' ? `${i.standing.position}${i.zone[0]}` : i.kind === 'gap' ? '⋮' : i.zone));
    expect(summary).toEqual([
      'promotion', '1p', '2p', '3p', '4p', '5p', '6p',
      '⋮', '14s', '15s', '16s',
      '⋮', 'relegation', '28r', '29r', '30r'
    ]);
    const me = items.find(i => i.kind === 'row' && i.standing.isYou);
    expect(me && me.kind === 'row' && me.standing.position).toBe(15);
  });

  it('keeps me visible when I am in the promotion zone, without extra rows', () => {
    const items = rankingItems(group(30, 4), 6, 3);
    const rows = items.filter(i => i.kind === 'row').map(i => (i.kind === 'row' ? i.standing.position : 0));
    expect(rows).toEqual([1, 2, 3, 4, 5, 6, 28, 29, 30]);
  });

  it('uses the counts from the server for small groups', () => {
    const items = rankingItems(group(8, 8, 2, 1));
    const zones = items.filter(i => i.kind === 'row').map(i => (i.kind === 'row' ? i.zone : ''));
    expect(zones[0]).toBe('promotion');
    expect(zones[zones.length - 1]).toBe('relegation');
  });

  it('each mode card and the tournament have their own banner scene, with their own sky', () => {
    const scenes = [...MODE_CARDS.map(c => BANNER_SCENES[c.mode]), BANNER_SCENES.Torneio];
    expect(new Set(scenes).size).toBe(4);
    expect(new Set(scenes.map(s => s.sky.join())).size).toBe(4);
  });
});
