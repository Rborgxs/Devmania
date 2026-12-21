// Taberna (placeholder: ainda não há arte própria). Paredes e piso da loja, mesas e uma placa.
// Única área multiplayer: os jogadores se veem pelo WorldHub. As mesas abrem as salas de chat.
import { GameMap } from '../lib/gamemap.mjs';
import { furniture, shopRoom } from './common.mjs';

export const WIDTH = 20;
export const HEIGHT = 14;

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('taberna', WIDTH, HEIGHT, gameRoot);
  shopRoom(map, 9);
  map.image('ui/icones/icon67-1.png', 9, 2);
  for (const [x, y] of [[2, 5], [8, 5], [14, 5], [2, 9], [14, 9]]) {
    furniture(map, 'mesaDupla', x, y);
    map.interactive('taberna', x, y, 4, 2, 'mesa');
  }
  furniture(map, 'caixas', 16, 1);
  return map;
}
