/**
 * Arte provisória, desenhada em canvas 2D no mesmo formato da arte final (docs/assets.md): folhas de
 * 8×8 quadros (parado nas linhas 0 a 3, andando nas linhas 4 a 7; direções SE, SW, NE, NW) e o tileset
 * de 24 tiles 64×64. Usada quando um arquivo de arte ainda não existe, no mapa (Phaser) e na Oficina.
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

type TileKind = 'flat' | 'block' | 'object';

interface TileSpec {
  color: string;
  kind: TileKind;
  height?: number;
  draw?: (ctx: Ctx, x: number, y: number) => void;
}

// Índices do tileset provisório, os mesmos dos mapas placeholder e da tabela em docs/arquitetura.md.
export const TILESET_COLUMNS = 8;
export const TILESET_ROWS = 3;

const TILES: TileSpec[] = [
  { color: '#6aa84f', kind: 'flat', draw: grass }, // 0 grama
  { color: '#c9b37e', kind: 'flat', draw: pebbles }, // 1 caminho
  { color: '#7f6a5a', kind: 'block', height: 28 }, // 2 parede
  { color: '#4a86c5', kind: 'flat', draw: ripples }, // 3 água
  { color: '#9c6b3f', kind: 'flat', draw: planks }, // 4 piso de madeira
  { color: '#2f6b2f', kind: 'object', draw: tree }, // 5 árvore
  { color: '#c9a27e', kind: 'block', height: 30, draw: windows }, // 6 parede de casa
  { color: '#5b3a1e', kind: 'flat' }, // 7 porta
  { color: '#8a5a2b', kind: 'object', draw: table }, // 8 mesa
  { color: '#6b4226', kind: 'block', height: 16 }, // 9 balcão
  { color: '#8c8c8c', kind: 'object', draw: rock }, // 10 pedra
  { color: '#6aa84f', kind: 'flat', draw: flowers }, // 11 flor
  { color: '#a83a3a', kind: 'flat' }, // 12 tapete
  { color: '#7a4f2a', kind: 'object', draw: barrel }, // 13 barril
  { color: '#e3cf98', kind: 'flat' }, // 14 areia
  { color: '#4f8a3a', kind: 'flat', draw: grass }, // 15 grama escura
  { color: '#a0703f', kind: 'flat', draw: planks }, // 16 ponte
  { color: '#8a6238', kind: 'object', draw: fence }, // 17 cerca
  { color: '#9aa4b0', kind: 'object', draw: fountain }, // 18 fonte
  { color: '#3f7f34', kind: 'object', draw: bush }, // 19 arbusto
  { color: '#3a3a3a', kind: 'object', draw: lantern }, // 20 lanterna
  { color: '#8a6238', kind: 'object', draw: sign }, // 21 placa
  { color: '#9b3b2e', kind: 'block', height: 32, draw: roof }, // 22 telhado
  { color: '#b9b2a4', kind: 'flat', draw: cobbles } // 23 calçada
];

/** Tileset provisório: 8×3 tiles de 64×64, com o losango de 64×32 na base. */
export function drawTileset(ctx: Ctx): void {
  TILES.forEach((tile, index) => {
    const x = (index % TILESET_COLUMNS) * 64;
    const y = Math.floor(index / TILESET_COLUMNS) * 64;
    if (tile.kind === 'object') {
      tile.draw?.(ctx, x, y);
      return;
    }
    const top = y + 32 - (tile.height ?? 0);
    if (tile.kind === 'block') {
      face(ctx, [[x, top + 16], [x + 32, top + 32], [x + 32, y + 64], [x, y + 48]], shade(tile.color, -30));
      face(ctx, [[x + 64, top + 16], [x + 32, top + 32], [x + 32, y + 64], [x + 64, y + 48]], shade(tile.color, -50));
    }
    face(ctx, diamond(x, top), tile.color);
    ctx.strokeStyle = 'rgba(0,0,0,0.15)';
    ctx.stroke();
    ctx.save();
    ctx.beginPath();
    diamond(x, top).forEach(([px, py], i) => (i === 0 ? ctx.moveTo(px, py) : ctx.lineTo(px, py)));
    ctx.closePath();
    ctx.clip();
    tile.draw?.(ctx, x, top);
    ctx.restore();
  });
}

type Point = [number, number];

function diamond(x: number, top: number): Point[] {
  return [[x + 32, top], [x + 64, top + 16], [x + 32, top + 32], [x, top + 16]];
}

function face(ctx: Ctx, points: Point[], color: string): void {
  ctx.fillStyle = color;
  ctx.beginPath();
  points.forEach(([px, py], i) => (i === 0 ? ctx.moveTo(px, py) : ctx.lineTo(px, py)));
  ctx.closePath();
  ctx.fill();
}

// Ruído estável por posição, para os detalhes não mudarem a cada desenho.
function noise(seed: number): number {
  const v = Math.sin(seed * 12.9898) * 43758.5453;
  return v - Math.floor(v);
}

function speckle(ctx: Ctx, x: number, top: number, color: string, count: number, size: number, seed: number): void {
  ctx.fillStyle = color;
  for (let i = 0; i < count; i++) {
    ctx.fillRect(x + 8 + noise(seed + i) * 48, top + 6 + noise(seed + i * 7) * 20, size, size);
  }
}

function grass(ctx: Ctx, x: number, top: number): void {
  speckle(ctx, x, top, 'rgba(255,255,255,0.12)', 10, 2, x + top);
  speckle(ctx, x, top, 'rgba(0,0,0,0.12)', 8, 2, x * 3 + top);
}

function pebbles(ctx: Ctx, x: number, top: number): void {
  speckle(ctx, x, top, 'rgba(90,70,40,0.35)', 9, 3, x + 11);
}

function cobbles(ctx: Ctx, x: number, top: number): void {
  ctx.strokeStyle = 'rgba(60,55,50,0.35)';
  for (let i = 0; i < 5; i++) {
    ctx.beginPath();
    ctx.moveTo(x + i * 16, top);
    ctx.lineTo(x + i * 16 - 32, top + 32);
    ctx.moveTo(x + i * 16 - 32, top);
    ctx.lineTo(x + i * 16, top + 32);
    ctx.stroke();
  }
}

function ripples(ctx: Ctx, x: number, top: number): void {
  ctx.strokeStyle = 'rgba(255,255,255,0.35)';
  for (const [dx, dy] of [[18, 10], [36, 18], [24, 22]]) {
    ctx.beginPath();
    ctx.moveTo(x + dx, top + dy);
    ctx.lineTo(x + dx + 8, top + dy);
    ctx.stroke();
  }
}

function planks(ctx: Ctx, x: number, top: number): void {
  ctx.strokeStyle = 'rgba(0,0,0,0.25)';
  for (let i = 1; i < 5; i++) {
    ctx.beginPath();
    ctx.moveTo(x + i * 13, top + 32);
    ctx.lineTo(x + i * 13 + 32, top);
    ctx.stroke();
  }
}

function flowers(ctx: Ctx, x: number, top: number): void {
  grass(ctx, x, top);
  const colors = ['#e06c9f', '#f2d16b', '#ffffff', '#b07cd8'];
  for (let i = 0; i < 7; i++) {
    ctx.fillStyle = colors[i % colors.length];
    ctx.fillRect(x + 14 + noise(i + 3) * 36, top + 8 + noise(i * 5 + 1) * 16, 3, 3);
  }
}

function windows(ctx: Ctx, x: number, top: number): void {
  ctx.fillStyle = 'rgba(255,255,255,0.08)';
  ctx.fillRect(x + 20, top + 10, 24, 12);
}

function roof(ctx: Ctx, x: number, top: number): void {
  ctx.strokeStyle = 'rgba(0,0,0,0.25)';
  for (let i = 1; i < 6; i++) {
    ctx.beginPath();
    ctx.moveTo(x, top + 16 + i * 3);
    ctx.lineTo(x + 64, top + 16 + i * 3);
    ctx.stroke();
  }
}

function shadow(ctx: Ctx, cx: number, cy: number, rx: number): void {
  ctx.fillStyle = 'rgba(0,0,0,0.25)';
  ctx.beginPath();
  ctx.ellipse(cx, cy, rx, rx / 2, 0, 0, Math.PI * 2);
  ctx.fill();
}

function tree(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 58, 16);
  ctx.fillStyle = '#5b3a1e';
  ctx.fillRect(x + 29, y + 40, 6, 18);
  for (const [dx, dy, r, c] of [[32, 30, 18, '#2f6b2f'], [24, 24, 12, '#3b8040'], [40, 22, 12, '#3b8040'], [32, 14, 11, '#4d9a4a']] as const) {
    ctx.fillStyle = c;
    ctx.beginPath();
    ctx.arc(x + dx, y + dy, r, 0, Math.PI * 2);
    ctx.fill();
  }
}

function bush(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 58, 14);
  for (const [dx, dy, r, c] of [[26, 50, 9, '#3f7f34'], [38, 50, 9, '#3f7f34'], [32, 44, 10, '#4f9a42']] as const) {
    ctx.fillStyle = c;
    ctx.beginPath();
    ctx.arc(x + dx, y + dy, r, 0, Math.PI * 2);
    ctx.fill();
  }
}

function rock(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 58, 13);
  ctx.fillStyle = '#8c8c8c';
  ctx.beginPath();
  ctx.ellipse(x + 32, y + 52, 13, 9, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = '#a8a8a8';
  ctx.fillRect(x + 25, y + 46, 8, 4);
}

function barrel(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 58, 11);
  ctx.fillStyle = '#7a4f2a';
  ctx.fillRect(x + 23, y + 34, 18, 24);
  ctx.fillStyle = '#3a3a3a';
  ctx.fillRect(x + 23, y + 39, 18, 2);
  ctx.fillRect(x + 23, y + 51, 18, 2);
}

function table(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 58, 18);
  ctx.fillStyle = '#5b3a1e';
  ctx.fillRect(x + 18, y + 44, 4, 14);
  ctx.fillRect(x + 42, y + 44, 4, 14);
  face(ctx, [[x + 32, y + 30], [x + 54, y + 40], [x + 32, y + 50], [x + 10, y + 40]], '#8a5a2b');
}

function fence(ctx: Ctx, x: number, y: number): void {
  ctx.fillStyle = '#6b4a2a';
  for (const dx of [14, 32, 50]) ctx.fillRect(x + dx - 2, y + 36 + (dx - 14) / 4, 4, 20);
  ctx.fillStyle = '#8a6238';
  face(ctx, [[x + 10, y + 40], [x + 54, y + 49], [x + 54, y + 53], [x + 10, y + 44]], '#8a6238');
  face(ctx, [[x + 10, y + 48], [x + 54, y + 57], [x + 54, y + 60], [x + 10, y + 51]], '#8a6238');
}

function fountain(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 56, 26);
  ctx.fillStyle = '#7f8893';
  ctx.beginPath();
  ctx.ellipse(x + 32, y + 50, 26, 12, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = '#4a86c5';
  ctx.beginPath();
  ctx.ellipse(x + 32, y + 47, 21, 8, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = '#9aa4b0';
  ctx.fillRect(x + 29, y + 22, 6, 24);
  ctx.fillStyle = '#bfe1ff';
  ctx.beginPath();
  ctx.arc(x + 32, y + 20, 6, 0, Math.PI * 2);
  ctx.fill();
}

function lantern(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 59, 6);
  ctx.fillStyle = '#3a3a3a';
  ctx.fillRect(x + 31, y + 18, 3, 40);
  ctx.fillRect(x + 26, y + 12, 12, 3);
  ctx.fillStyle = '#ffd166';
  ctx.fillRect(x + 27, y + 15, 10, 9);
  ctx.fillStyle = 'rgba(255,209,102,0.25)';
  ctx.beginPath();
  ctx.arc(x + 32, y + 19, 12, 0, Math.PI * 2);
  ctx.fill();
}

function sign(ctx: Ctx, x: number, y: number): void {
  shadow(ctx, x + 32, y + 59, 8);
  ctx.fillStyle = '#5b3a1e';
  ctx.fillRect(x + 30, y + 36, 4, 22);
  ctx.fillStyle = '#a0703f';
  ctx.fillRect(x + 18, y + 26, 28, 14);
  ctx.fillStyle = 'rgba(0,0,0,0.35)';
  ctx.fillRect(x + 22, y + 31, 20, 2);
  ctx.fillRect(x + 22, y + 35, 14, 2);
}

function shade(hex: string, amount: number): string {
  const value = parseInt(hex.slice(1), 16);
  const clamp = (v: number) => Math.max(0, Math.min(255, v));
  const r = clamp((value >> 16) + amount);
  const g = clamp(((value >> 8) & 0xff) + amount);
  const b = clamp((value & 0xff) + amount);
  return `rgb(${r}, ${g}, ${b})`;
}
