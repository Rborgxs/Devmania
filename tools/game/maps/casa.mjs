// Casa do jogador (a partir de casa/Interior1.tmx): o guarda-roupa abre as skins; a mesa, o perfil.
import { GameMap } from '../lib/gamemap.mjs';
import { packMap, stampRel } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('casa', 18, 14, gameRoot);
  stampRel(map, packMap(sourceRoot, 'casa', 'Interior1.tmx'), 4, 4, 18, 14, 0, 0);
  // Sala principal e o corredor até a porta; a cozinha e os quartos da esquerda ficam só de cenário.
  map.walkable(
    [[5, 4, 7, 8], [12, 10, 5, 2], [14, 12, 1, 1]],
    [[5, 3, 2, 2], [7, 4], [10, 4, 2, 1], [11, 5], [7, 7, 3, 3]]
  );
  map.door('mundo', 'entrada-casa', 14, 12, 1, 1);
  map.spawn('entrada', 14, 10);
  map.interactive('skins', 10, 3, 2, 1, 'guarda-roupa');
  map.interactive('perfil', 7, 7, 3, 3, 'mesa');
  map.npc('gato', 6, 10, { anim: 'idle' });
  return map;
}
