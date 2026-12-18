/**
 * Arte provisória, desenhada em canvas 2D no mesmo formato da arte final (docs/assets.md): folhas de
 * 8×8 quadros (parado nas linhas 0 a 3, andando nas linhas 4 a 7; direções SE, SW, NE, NW) e o tileset
 * de 16 tiles 64×64. Usada quando um arquivo de arte ainda não existe, no mapa (Phaser) e na Oficina.
 */
import { ItemSlot } from '../../../../../core/api/shop.models';
import { AVATAR_FRAME, DIRECTIONS, IDLE_FRAMES, PET_FRAME, SHEET_COLUMNS, WALK_FRAMES } from './world-logic';

type Ctx = CanvasRenderingContext2D;

/** Cor estável para um id (o mesmo item tem sempre a mesma cor). */
export function colorFor(id: number, lightness = 50): string {
  const hue = (id * 137.508) % 360;
  return `hsl(${hue.toFixed(0)}, 60%, ${lightness}%)`;
}

/** Desenha a folha inteira (8×8 quadros) chamando <paramref name="frame"/> em cada quadro usado. */
function sheet(ctx: Ctx, size: number, frame: (x: number, y: number, dirIndex: number, step: number, walking: boolean) => void): void {
  for (let row = 0; row < SHEET_COLUMNS; row++) {
    const walking = row >= 4;
    const dirIndex = row % 4;
    const count = walking ? WALK_FRAMES : IDLE_FRAMES;
    for (let col = 0; col < count; col++) {
      frame(col * size, row * size, dirIndex, col, walking);
    }
  }
}

/** Balanço do passo: sobe e desce o corpo e alterna as pernas. */
function bob(step: number, walking: boolean): number {
  return walking ? (step % 2 === 0 ? 0 : -2) : step % 4 === 2 ? -1 : 0;
}

/** Frente (SE, SW) mostra o rosto; costas (NE, NW) não. Oeste (SW, NW) espelha. */
function facing(dirIndex: number): { front: boolean; west: boolean } {
  const direction = DIRECTIONS[dirIndex];
  return { front: direction === 'SE' || direction === 'SW', west: direction === 'SW' || direction === 'NW' };
}

/** Corpo base: cabeça, tronco e pernas (pele e roupa de baixo neutras). */
export function drawBodySheet(ctx: Ctx): void {
  sheet(ctx, AVATAR_FRAME, (x, y, dirIndex, step, walking) => {
    const dy = bob(step, walking);
    const { front, west } = facing(dirIndex);
    const leg = walking ? (step % 2 === 0 ? 3 : -3) : 0;
    ctx.fillStyle = '#3b2f2f';
    ctx.fillRect(x + 25 + leg, y + 46 + dy, 6, 14);
    ctx.fillRect(x + 33 - leg, y + 46 + dy, 6, 14);
    ctx.fillStyle = '#c9a27e';
    ctx.fillRect(x + 22, y + 28 + dy, 20, 20);
    ctx.beginPath();
    ctx.arc(x + 32, y + 18 + dy, 10, 0, Math.PI * 2);
    ctx.fill();
    if (front) {
      ctx.fillStyle = '#1b1b1b';
      const shift = west ? -3 : 3;
      ctx.fillRect(x + 28 + shift, y + 16 + dy, 2, 3);
      ctx.fillRect(x + 34 + shift, y + 16 + dy, 2, 3);
    }
  });
}

/** Item de um slot, por cima do corpo, nos mesmos quadros. */
export function drawItemSheet(ctx: Ctx, slot: ItemSlot, itemId: number): void {
  const color = colorFor(itemId);
  const dark = colorFor(itemId, 30);
  sheet(ctx, AVATAR_FRAME, (x, y, dirIndex, step, walking) => {
    const dy = bob(step, walking);
    const { west } = facing(dirIndex);
    ctx.fillStyle = color;
    switch (slot) {
      case 'Head':
        ctx.fillRect(x + 21, y + 7 + dy, 22, 6);
        ctx.fillRect(x + 25, y + 2 + dy, 14, 6);
        break;
      case 'Torso':
        ctx.fillRect(x + 21, y + 28 + dy, 22, 18);
        ctx.fillStyle = dark;
        ctx.fillRect(x + 21, y + 42 + dy, 22, 4);
        break;
      case 'Back':
        ctx.fillStyle = dark;
        ctx.fillRect(x + (west ? 38 : 16), y + 27 + dy, 10, 26);
        break;
      case 'Feet':
        ctx.fillRect(x + 23, y + 56 + dy, 9, 5);
        ctx.fillRect(x + 33, y + 56 + dy, 9, 5);
        break;
      case 'Weapon': {
        const hand = west ? x + 16 : x + 46;
        ctx.fillStyle = dark;
        ctx.fillRect(hand, y + 34 + dy, 3, 8);
        ctx.fillStyle = color;
        ctx.fillRect(hand - 1, y + 14 + dy, 5, 22);
        break;
      }
      default:
        break;
    }
  });
}

/** Pet: um bichinho redondo com orelhas, na cor do pet. */
export function drawPetSheet(ctx: Ctx, itemId: number): void {
  const color = colorFor(itemId, 55);
  sheet(ctx, PET_FRAME, (x, y, dirIndex, step, walking) => {
    const dy = walking ? (step % 2 === 0 ? 0 : -2) : 0;
    const { front, west } = facing(dirIndex);
    ctx.fillStyle = color;
    ctx.beginPath();
    ctx.ellipse(x + 16, y + 21 + dy, 10, 8, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillRect(x + 8, y + 9 + dy, 4, 6);
    ctx.fillRect(x + 20, y + 9 + dy, 4, 6);
    if (front) {
      ctx.fillStyle = '#1b1b1b';
      const shift = west ? -2 : 2;
      ctx.fillRect(x + 12 + shift, y + 18 + dy, 2, 2);
      ctx.fillRect(x + 18 + shift, y + 18 + dy, 2, 2);
    }
  });
}

/** Cores e alturas dos 16 tiles do tileset provisório (mesmos índices dos mapas placeholder). */
const TILES: { color: string; height: number }[] = [
  { color: '#6aa84f', height: 0 }, // 0 grama
  { color: '#c9b37e', height: 0 }, // 1 caminho
  { color: '#7f6a5a', height: 22 }, // 2 parede
  { color: '#4a86c5', height: 0 }, // 3 água
  { color: '#9c6b3f', height: 0 }, // 4 piso de madeira
  { color: '#2f6b2f', height: 40 }, // 5 árvore
  { color: '#b5553c', height: 30 }, // 6 casa
  { color: '#5b3a1e', height: 0 }, // 7 porta
  { color: '#8a5a2b', height: 14 }, // 8 mesa
  { color: '#6b4226', height: 16 }, // 9 balcão
  { color: '#8c8c8c', height: 12 }, // 10 pedra
  { color: '#e06c9f', height: 0 }, // 11 flor
  { color: '#a83a3a', height: 0 }, // 12 tapete
  { color: '#7a4f2a', height: 18 }, // 13 barril
  { color: '#d9c38c', height: 0 }, // 14 mural
  { color: '#000000', height: 0 } // 15 livre
];

/** Tileset provisório: 8×2 tiles de 64×64, com o losango de 64×32 na base e altura para paredes e objetos. */
export function drawTileset(ctx: Ctx): void {
  TILES.forEach((tile, index) => {
    if (index === 15) return;
    const x = (index % 8) * 64;
    const y = Math.floor(index / 8) * 64;
    const top = y + 32 - tile.height;
    const diamond = (dy: number, color: string) => {
      ctx.fillStyle = color;
      ctx.beginPath();
      ctx.moveTo(x + 32, dy);
      ctx.lineTo(x + 64, dy + 16);
      ctx.lineTo(x + 32, dy + 32);
      ctx.lineTo(x, dy + 16);
      ctx.closePath();
      ctx.fill();
    };
    if (tile.height > 0) {
      // Faces laterais do bloco.
      ctx.fillStyle = shade(tile.color, -30);
      ctx.beginPath();
      ctx.moveTo(x, top + 16);
      ctx.lineTo(x + 32, top + 32);
      ctx.lineTo(x + 32, y + 64);
      ctx.lineTo(x, y + 48);
      ctx.closePath();
      ctx.fill();
      ctx.fillStyle = shade(tile.color, -50);
      ctx.beginPath();
      ctx.moveTo(x + 64, top + 16);
      ctx.lineTo(x + 32, top + 32);
      ctx.lineTo(x + 32, y + 64);
      ctx.lineTo(x + 64, y + 48);
      ctx.closePath();
      ctx.fill();
    }
    diamond(top, tile.color);
    ctx.strokeStyle = 'rgba(0,0,0,0.15)';
    ctx.stroke();
  });
}

function shade(hex: string, amount: number): string {
  const value = parseInt(hex.slice(1), 16);
  const clamp = (v: number) => Math.max(0, Math.min(255, v));
  const r = clamp((value >> 16) + amount);
  const g = clamp(((value >> 8) & 0xff) + amount);
  const b = clamp((value & 0xff) + amount);
  return `rgb(${r}, ${g}, ${b})`;
}
