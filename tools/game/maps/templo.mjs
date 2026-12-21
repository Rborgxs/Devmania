// Templo em ruínas (a partir de templo/Ruined_temple_interior.tmx): cultistas, líder e fantasma, só de cenário.
import { GameMap } from '../lib/gamemap.mjs';
import { packMap, stampRel } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('templo', 22, 17, gameRoot);
  stampRel(map, packMap(sourceRoot, 'templo', 'Ruined_temple_interior.tmx'), 0, 0, 22, 17, 0, 0);
  map.walkable(
    [[2, 5, 18, 10], [10, 15, 2, 1]],
    [[8, 4, 7, 1], [10, 5, 2, 4], [4, 4, 2, 2], [3, 5, 4, 2], [7, 5], [7, 7], [14, 5], [14, 7], [16, 6, 3, 3],
      [2, 10, 2, 2], [6, 11, 2, 1], [9, 11, 1, 3], [12, 11, 1, 3], [13, 11, 1, 1], [15, 10, 2, 2], [19, 10, 1, 2], [4, 14, 1, 1], [17, 13, 1, 2]]
  );
  map.door('mundo', 'entrada-templo', 10, 15, 2, 1);
  map.spawn('entrada', 11, 13);
  map.interactive('eventos', 9, 5, 4, 3, 'altar');
  map.npc('lider', 11, 9, { anim: 'invoca' });
  map.npc('fantasma', 11, 3);
  [[5, 9], [7, 10], [14, 9], [17, 9], [6, 13], [15, 13]].forEach(([x, y], i) => map.npc(`cultista-${i + 1}`, x, y, { anim: 'reza' }));
  return map;
}
