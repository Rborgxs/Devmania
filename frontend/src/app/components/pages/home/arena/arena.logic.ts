import { LeagueStandingDto, MyLeagueDto } from '../../../../core/api/league.models';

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

// Um banner por modo, sem repetir: o foco mostra o trecho marcante da imagem no card estreito.
export const MODE_CARDS = [
  { mode: 'Fit' as const, title: 'Fit', text: 'Escreva a solução do zero.', bits: '×1.0', image: '/assets/backgrounds/bg_quest_1.jpeg', focus: '58% 60%', color: '#6fd46f' },
  { mode: 'Fix' as const, title: 'Fix', text: 'Ache e conserte o bug.', bits: '×1.2', image: '/assets/backgrounds/bg_quest_2.jpeg', focus: '53% 40%', color: '#5b8fe0' },
  { mode: 'Style' as const, title: 'Style', text: 'Recrie o layout pedido.', bits: '×1.1', image: '/assets/backgrounds/bg_quest_3.jpeg', focus: '64% 35%', color: '#a77ef0' }
];

export const TOURNAMENT_IMAGE = '/assets/backgrounds/landscape_bg.png';
export const TOURNAMENT_FOCUS = '10% 45%';
