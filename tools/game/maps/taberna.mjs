// Taberna (placeholder: ainda não há arte própria). Paredes e piso da loja, mesas e uma placa.
// Área multiplayer: os jogadores se veem pelo WorldHub. As salas e o chat ficam nas colunas ao lado do mapa.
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
  }
  furniture(map, 'caixas', 16, 1);
  return map;
}
