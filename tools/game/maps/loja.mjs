// Shopping: salão amplo com o balcão do vendedor, a forja do mestre-vidreiro, estantes e mesas de exposição.
import { GameMap } from '../lib/gamemap.mjs';
import { furniture, packMap, shopRoom, stampRel } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('loja', 26, 18, gameRoot);
  shopRoom(map, 12);
  // A forja e a luz animada, tiradas do interior do vidreiro, no canto esquerdo.
  const vidreiro = packMap(sourceRoot, 'vidreiro', 'Interior.tmx');
  stampRel(map, vidreiro, 7, 1, 4, 5, 2, 0, { skip: name => !/^(forge|light)$/i.test(name), collide: false });
  map.block(2, 4, 4, 1);
  map.npc('mestre-vidreiro', 4, 6, { anim: 'trabalhando' });

  ['estanteCheia', 'estanteCheia2', 'estanteCheia'].forEach((kind, i) => furniture(map, kind, 8 + i * 4, 1));
  furniture(map, 'estanteVazia', 21, 1);
  furniture(map, 'mesaDupla', 10, 7);
  furniture(map, 'mesaDupla', 14, 7);
  map.npc('vendedor', 13, 6, { abre: 'loja' });
  map.interactive('loja', 10, 7, 8, 2, 'balcao');
  for (const [x, y] of [[3, 11], [7, 11], [17, 11], [21, 11]]) furniture(map, 'mesaAzul', x, y);
  for (const [x, y] of [[2, 14], [22, 14]]) furniture(map, 'vaso', x, y);
  furniture(map, 'caixas', 22, 6);
  map.npc('cliente', 19, 9);
  return map;
}
