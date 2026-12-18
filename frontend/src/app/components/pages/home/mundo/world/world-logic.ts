/**
 * Regras do mapa que não dependem do Phaser (seção 13.1): movimento isométrico, direção da animação,
 * quadros das folhas de sprites e destino das portas. A especificação da arte está em docs/assets.md.
 */
import { WorldDirection } from '../../../../../core/api/world.models';

/** Tile do mapa: losango de 64×32 (o tileset tem tiles de 64×64, com o losango na base). */
export const TILE_WIDTH = 64;
export const TILE_HEIGHT = 32;

/** Avatar: folha 512×512 de quadros 64×64; pet: folha 256×256 de quadros 32×32. 8 colunas × 8 linhas. */
export const AVATAR_FRAME = 64;
export const PET_FRAME = 32;
export const SHEET_COLUMNS = 8;

/** Ordem das linhas na folha: 0 a 3 parado, 4 a 7 andando, nas direções SE, SW, NE, NW. */
export const DIRECTIONS: readonly WorldDirection[] = ['SE', 'SW', 'NE', 'NW'];
export const IDLE_FRAMES = 4;
export const WALK_FRAMES = 8;

/** Velocidade do personagem, em tiles por segundo. */
export const SPEED_TILES_PER_SECOND = 4.5;

/** Distância (em tiles) até a porta em que aparece o "E: entrar". */
export const DOOR_REACH = 1;

/**
 * A skin (assets/icons/mainavatar.png, 500×500) tem o corpo entre y 53 e 439: o pé fica a 88% da
 * altura e o personagem é desenhado com cerca de 72 px.
 */
export const SKIN_SIZE = 500;
export const SKIN_FEET = 440 / SKIN_SIZE;
export const SKIN_SCALE = 72 / (440 - 53);

export interface Keys {
  up: boolean;
  down: boolean;
  left: boolean;
  right: boolean;
}

export interface Vector {
  x: number;
  y: number;
}

/**
 * Teclas (direções da tela) → deslocamento na grade isométrica, normalizado. Na tela, "cima" é
 * x−1, y−1 da grade; "direita" é x+1, y−1; e assim por diante.
 */
export function keysToGrid(keys: Keys): Vector {
  let x = 0;
  let y = 0;
  if (keys.up) { x -= 1; y -= 1; }
  if (keys.down) { x += 1; y += 1; }
  if (keys.left) { x -= 1; y += 1; }
  if (keys.right) { x += 1; y -= 1; }
  const length = Math.hypot(x, y);
  return length === 0 ? { x: 0, y: 0 } : { x: x / length, y: y / length };
}

/**
 * Direção da animação para um deslocamento na grade: +x é SE, +y é SW, −x é NW, −y é NE. Nas
 * diagonais da tela (empate), vale a direção da tecla: cima NE, baixo SW, esquerda NW, direita SE.
 */
export function directionOf(delta: Vector, previous: WorldDirection): WorldDirection {
  const ax = Math.abs(delta.x);
  const ay = Math.abs(delta.y);
  if (ax < 1e-6 && ay < 1e-6) return previous;
  if (Math.abs(ax - ay) < 1e-6) {
    if (delta.x < 0 && delta.y < 0) return 'NE';
    if (delta.x > 0 && delta.y > 0) return 'SW';
    return delta.x < 0 ? 'NW' : 'SE';
  }
  if (ax > ay) return delta.x > 0 ? 'SE' : 'NW';
  return delta.y > 0 ? 'SW' : 'NE';
}

/**
 * Ponto da grade (contínuo: o tile i vai de i a i+1) → tela, com o pé no centro do losango.
 * Mesma projeção que o Phaser usa para desenhar os tiles isométricos.
 */
export function gridToScreen(grid: Vector, origin: Vector = { x: 0, y: 0 }): Vector {
  return {
    x: origin.x + (grid.x - grid.y) * (TILE_WIDTH / 2) + TILE_WIDTH / 2,
    y: origin.y + (grid.x + grid.y) * (TILE_HEIGHT / 2)
  };
}

/** No Tiled isométrico, a posição dos objetos é em "pixels de tile": a altura do tile por tile. */
export function tiledToGrid(x: number, y: number, tileHeight = TILE_HEIGHT): Vector {
  return { x: x / tileHeight, y: y / tileHeight };
}

/** Quadros de uma animação na folha (8 colunas): parado usa 4 quadros, andando usa 8. */
export function animationFrames(direction: WorldDirection, walking: boolean): number[] {
  const row = DIRECTIONS.indexOf(direction) + (walking ? 4 : 0);
  const count = walking ? WALK_FRAMES : IDLE_FRAMES;
  return Array.from({ length: count }, (_, i) => row * SHEET_COLUMNS + i);
}

export interface Rect {
  x: number;
  y: number;
  width: number;
  height: number;
}

export function inside(point: Vector, rect: Rect): boolean {
  return point.x >= rect.x && point.x < rect.x + rect.width && point.y >= rect.y && point.y < rect.y + rect.height;
}

/** Distância do ponto até o retângulo (0 dentro dele). */
export function distanceTo(point: Vector, rect: Rect): number {
  const dx = Math.max(rect.x - point.x, 0, point.x - (rect.x + rect.width));
  const dy = Math.max(rect.y - point.y, 0, point.y - (rect.y + rect.height));
  return Math.hypot(dx, dy);
}

/** A porta mais próxima ao alcance, ou nula. */
export function nearestDoor<T extends Rect>(point: Vector, doors: readonly T[], reach = DOOR_REACH): T | null {
  let best: T | null = null;
  let bestDistance = reach;
  for (const door of doors) {
    const distance = distanceTo(point, door);
    if (distance <= bestDistance) {
      best = door;
      bestDistance = distance;
    }
  }
  return best;
}

/** Oeste (SW, NW) espelha a skin, que olha para a direita. */
export function facesLeft(direction: WorldDirection): boolean {
  return direction === 'SW' || direction === 'NW';
}

/** Para onde leva cada porta (propriedade "destino" no Tiled). */
export type DoorTarget =
  | { kind: 'route'; path: string }
  | { kind: 'scene'; scene: 'World' | 'Tavern' }
  | { kind: 'soon'; label: string };

export function doorTarget(destino: string): DoorTarget | null {
  switch (destino) {
    case 'oficina':
      return { kind: 'route', path: '/oficina' };
    case 'veterinario':
      return { kind: 'route', path: '/veterinario' };
    case 'taberna':
      return { kind: 'scene', scene: 'Tavern' };
    case 'mundo':
      return { kind: 'scene', scene: 'World' };
    case 'academia':
      return { kind: 'soon', label: 'Academia' };
    case 'biblioteca':
      return { kind: 'soon', label: 'Biblioteca' };
    case 'casa':
      return { kind: 'soon', label: 'Casa' };
    default:
      return null;
  }
}
