// Casa do jogador (a partir de casa/Interior1.tmx): guarda-roupa (skins), mesa (perfil) e convites de visita.
import { GameMap } from '../lib/gamemap.mjs';
import { packMap, stampRel } from './common.mjs';

export const WIDTH = 18;
export const HEIGHT = 14;

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('casa', WIDTH, HEIGHT, gameRoot);
  stampRel(map, packMap(sourceRoot, 'casa', 'Interior1.tmx'), 4, 4, WIDTH, HEIGHT, 0, 0);
  // Sala, corredor da escada, quarto da esquerda (pela porta do fundo), corredor de baixo e cozinha (pelo arco).
  map.walkable(
    [
      [5, 4, 7, 8], [1, 6, 5, 1], [2, 7, 2, 2], [1, 9, 4, 3],
      [12, 9, 5, 3], [14, 6, 2, 3], [12, 3, 5, 3], [14, 12, 1, 1]
    ],
    [
      [5, 4, 2, 1], [7, 4], [10, 4, 2, 1], [11, 5], [7, 7, 3, 3],
      [1, 9, 2, 2], [4, 10, 1, 2], [13, 3, 4, 2], [12, 3], [12, 5, 2, 1], [16, 5]
    ]
  );
  map.door('mundo', 'entrada-casa', 14, 12, 1, 1);
  map.spawn('entrada', 14, 10);
  map.interactive('skins', 10, 3, 2, 1, 'guarda-roupa');
  map.interactive('perfil', 7, 7, 3, 3, 'mesa');
  map.interactive('convidar', 1, 9, 2, 2, 'convites');
  map.npc('gato', 6, 10, { anim: 'idle' });
  return map;
}
