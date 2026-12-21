// Academia: sala de pedra com mesas e tochas; o instrutor abre os treinos.
import { GameMap } from '../lib/gamemap.mjs';
import { furniture, stoneRoom } from './common.mjs';

const FIRE = 'tilesets/interiores-pedra/fogo.png';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('academia', 18, 12, gameRoot);
  stoneRoom(map, 8);
  for (const x of [2, 15]) map.put('Decoracao', x, 2, FIRE, 0, { sub: 2 });
  for (const [x, y] of [[2, 5], [7, 5], [12, 5], [2, 8], [12, 8]]) furniture(map, 'mesaAzul', x, y);
  map.npc('explorador', 8, 7, { abre: 'academia', anim: 'explorando' });
  return map;
}
