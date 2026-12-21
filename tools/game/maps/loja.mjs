// Shopping (a partir de vidreiro/Interior.tmx): o vendedor e o balcão abrem a loja.
import { GameMap } from '../lib/gamemap.mjs';
import { packMap, stampRel } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('loja', 15, 18, gameRoot);
  stampRel(map, packMap(sourceRoot, 'vidreiro', 'Interior.tmx'), 2, 1, 15, 18, 0, 0);
  // Só o salão de baixo é andável; a forja (em cima) fica de cenário.
  map.walkable([[3, 13, 8, 2], [6, 15, 2, 1]], [[5, 14], [8, 14]]);
  map.door('mundo', 'entrada-loja', 6, 15, 2, 1);
  map.spawn('entrada', 7, 13);
  map.interactive('loja', 3, 11, 8, 2, 'balcao');
  map.npc('vendedor', 9, 13, { abre: 'loja' });
  map.npc('mestre-vidreiro', 7, 5, { anim: 'trabalhando' });
  map.npc('cliente', 4, 14);
  return map;
}
