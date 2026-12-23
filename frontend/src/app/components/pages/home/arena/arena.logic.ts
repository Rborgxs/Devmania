import { LeagueStandingDto, MyLeagueDto } from '../../../../core/api/league.models';
import { League } from '../../../../core/api/api.models';

export type RankingItem =
  | { kind: 'band'; zone: 'promotion' | 'relegation'; label: string }
  | { kind: 'row'; standing: LeagueStandingDto; zone: 'promotion' | 'stay' | 'relegation' }
  | { kind: 'gap' };

// Linhas do Ranking da coluna: a zona de promoção inteira, a minha linha (com as vizinhas) se eu estiver no meio,
// "⋮" onde pular e a zona de rebaixamento. As zonas vêm do servidor (promotionCount / relegationCount).
export function rankingItems(league: MyLeagueDto, maxTop = 6, maxBottom = 3): RankingItem[] {
  const list = [...league.standings].sort((a, b) => a.position - b.position);
  const total = list.length;
  if (total === 0) return [];

  const promo = Math.min(league.promotionCount, total);
  const releg = Math.min(league.relegationCount, total - promo);
  const zoneOf = (index: number): 'promotion' | 'stay' | 'relegation' =>
    index < promo ? 'promotion' : index >= total - releg ? 'relegation' : 'stay';

  const shown = new Set<number>();
  for (let i = 0; i < Math.min(promo, maxTop); i++) shown.add(i);
  for (let i = Math.max(promo, total - Math.min(releg, maxBottom)); i < total; i++) if (zoneOf(i) === 'relegation') shown.add(i);
  const me = list.findIndex(s => s.isYou);
  if (me >= 0) for (const i of [me - 1, me, me + 1]) if (i >= 0 && i < total && (zoneOf(i) === 'stay' || i === me)) shown.add(i);
  // Sem zonas (grupo pequeno): mostra o topo.
  if (promo === 0 && releg === 0) for (let i = 0; i < Math.min(total, maxTop + maxBottom); i++) shown.add(i);

  const items: RankingItem[] = [];
  let previous = -1;
  let bandRelegation = false;
  if (promo > 0) items.push({ kind: 'band', zone: 'promotion', label: '▲ Zona de promoção' });
  for (const index of [...shown].sort((a, b) => a - b)) {
    const zone = zoneOf(index);
    if (zone === 'relegation' && !bandRelegation) {
      if (index - previous > 1) items.push({ kind: 'gap' });
      items.push({ kind: 'band', zone: 'relegation', label: '▼ Zona de rebaixamento' });
      bandRelegation = true;
    } else if (previous >= 0 && index - previous > 1) {
      items.push({ kind: 'gap' });
    }
    items.push({ kind: 'row', standing: list[index], zone });
    previous = index;
  }
  if (previous < total - 1 && !bandRelegation) items.push({ kind: 'gap' });
  return items;
}

// Os três modos da faixa de baixo. A arte de cada card é gerada por código (app-mode-banner), uma cena por modo.
export const MODE_CARDS = [
  { mode: 'Fit' as const, title: 'Feat', text: 'Escreva a solução do zero.', bits: '×1.0', color: '#6fd46f' },
  { mode: 'Fix' as const, title: 'Fix', text: 'Ache e conserte o bug.', bits: '×1.2', color: '#5b8fe0' },
  { mode: 'Style' as const, title: 'Style', text: 'Recrie o layout pedido.', bits: '×1.1', color: '#a77ef0' }
];

export const TOURNAMENT_COLOR = '#e0b84a';

// As 7 ligas, espelhando LeagueRules do backend: divisões, o que libera, métrica do ranking e as zonas da semana
// (num grupo de 30). O Cristal é o top 100 global, sem grupo.
export interface LeagueInfo {
  league: League;
  divisions: number;
  unlocks: string[];
  metric: 'Bits' | 'Rating';
  promotion: number;
  relegation: number;
}

export const LEAGUE_INFO: readonly LeagueInfo[] = [
  { league: 'Madeira', divisions: 4, unlocks: ['Modo Feat'], metric: 'Bits', promotion: 10, relegation: 0 },
  { league: 'Pedra', divisions: 4, unlocks: [], metric: 'Bits', promotion: 8, relegation: 3 },
  { league: 'Safira', divisions: 4, unlocks: ['Modo Fix', 'Rating visível na liga', 'Torneios'], metric: 'Bits', promotion: 6, relegation: 5 },
  { league: 'Rubi', divisions: 4, unlocks: ['Modo Style'], metric: 'Bits', promotion: 4, relegation: 5 },
  { league: 'Ametista', divisions: 3, unlocks: ['Ranking por rating'], metric: 'Rating', promotion: 3, relegation: 5 },
  { league: 'Diamante', divisions: 3, unlocks: [], metric: 'Rating', promotion: 2, relegation: 5 },
  { league: 'Cristal', divisions: 1, unlocks: ['Top 100 global'], metric: 'Rating', promotion: 0, relegation: 0 }
];
