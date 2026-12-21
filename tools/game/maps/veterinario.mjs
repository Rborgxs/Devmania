// Veterinário: consultório com o balcão que abre a tela dos pets.
import { GameMap } from '../lib/gamemap.mjs';
import { furniture, shopRoom } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('veterinario', 20, 14, gameRoot);
  shopRoom(map, 9);
  furniture(map, 'estanteCheia', 1, 1);
  furniture(map, 'estanteCheia2', 16, 1);
  furniture(map, 'mesaDupla', 8, 5);
  map.interactive('pets', 8, 5, 4, 2, 'balcao');
  furniture(map, 'caixas', 2, 9);
  furniture(map, 'caixas', 15, 9);
  furniture(map, 'vaso', 5, 4);
  furniture(map, 'vaso', 13, 4);
  return map;
}
