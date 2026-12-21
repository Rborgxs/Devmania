// Veterinário: quintal com cercado e animais; o balcão abre a tela dos pets.
import { GameMap } from '../lib/gamemap.mjs';
import { T, fence, furniture } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('veterinario', 24, 16, gameRoot);
  map.fill('Chao', 0, 0, 24, 16, ...T.grass);
  fence(map, 0, 0, 24, 16, [11, 2]);
  map.door('mundo', 'entrada-veterinario', 11, 15, 2, 1);
  map.spawn('entrada', 12, 13);
  furniture(map, 'mesaDupla', 3, 2);
  map.interactive('pets', 3, 2, 4, 3, 'balcao');
  furniture(map, 'caixas', 18, 2);
  fence(map, 9, 4, 12, 8, [14, 2]);
  const animals = ['touro', 'ovelha', 'pintinho', 'porquinho', 'galo', 'peru'];
  animals.forEach((id, i) => {
    const x = 11 + (i % 3) * 3, y = 6 + Math.floor(i / 3) * 3;
    map.route(`rota-${id}`, [[x, y], [x + 1, y], [x + 1, y + 1], [x, y + 1]]);
    map.npc(id, x, y, { rota: `rota-${id}` });
  });
  return map;
}
