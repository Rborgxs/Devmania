// Biblioteca: sala de pedra com estantes; a mesa do acervo abre a tela da Biblioteca.
import { GameMap } from '../lib/gamemap.mjs';
import { furniture, stoneRoom } from './common.mjs';

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('biblioteca', 18, 12, gameRoot);
  stoneRoom(map, 8);
  ['estanteCheia', 'estanteVazia', 'estanteCheia2', 'estanteVazia2', 'estanteCheia'].forEach((kind, i) => furniture(map, kind, 1 + i * 3 + (i > 1 ? 1 : 0), 1));
  furniture(map, 'mesaDupla', 7, 6);
  map.interactive('biblioteca', 7, 6, 4, 2, 'acervo');
  map.npc('bibliotecario', 13, 7, { anim: 'escrevendo' });
  return map;
}
