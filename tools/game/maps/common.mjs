import { join } from 'node:path';
import { bounds, parseTmx } from '../lib/tmx.mjs';

const cache = new Map();

// .tmx de um pacote, com o retângulo usado (os mapas dos pacotes são infinitos).
export function packMap(sourceRoot, pack, file) {
  const key = `${pack}/${file}`;
  if (!cache.has(key)) {
    const tmx = parseTmx(join(sourceRoot, pack, 'Tiled_files', file));
    cache.set(key, { tmx, pack, area: bounds(tmx) });
  }
  return cache.get(key);
}

// Cola o recorte (rx, ry, w, h), relativo ao canto do mapa do pacote, em (ox, oy).
export function stampRel(map, source, rx, ry, w, h, ox, oy, options) {
  map.stamp(source.tmx, source.pack, { x: source.area.x + rx, y: source.area.y + ry, width: w, height: h }, ox, oy, options);
}

export const T = {
  grass: ['tilesets/casa/exterior.png', 308],
  dirt: ['tilesets/casa/exterior.png', 359],
  stone: ['tilesets/mundo/estrada-1.png', 32],
  roadGrass: ['tilesets/mundo/estrada-1-grama.png', 32],
  plate: ['tilesets/casa/exterior.png', 133]
};

// Estrada de 3 tiles em L: primeiro na horizontal, depois na vertical.
// As células viram estrada de verdade em edgeRoads, que escolhe borda ou miolo pelos vizinhos.
export function road(map, x0, y0, x1, y1, width = 3) {
  map.roads ??= new Set();
  const xa = Math.min(x0, x1), xb = Math.max(x0, x1);
  const ya = Math.min(y0, y1), yb = Math.max(y0, y1);
  const half = Math.floor(width / 2);
  for (let x = xa - half; x <= xb + half; x++) for (let k = -half; k <= half; k++) map.roads.add(`${x},${y0 + k}`);
  for (let y = ya - half; y <= yb + half; y++) for (let k = -half; k <= half; k++) map.roads.add(`${x1 + k},${y}`);
}

export function area(map, x, y, w, h) {
  map.roads ??= new Set();
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) map.roads.add(`${x + i},${y + j}`);
}

// Autotile das estradas com o tileset de pedra com grama (bloco 3×3 no canto do tileset).
export function edgeRoads(map, keep = () => true) {
  const [key] = T.roadGrass;
  const has = (x, y) => map.roads.has(`${x},${y}`);
  for (const cell of map.roads) {
    const [x, y] = cell.split(',').map(Number);
    if (x < 0 || y < 0 || x >= map.width || y >= map.height || !keep(x, y)) continue;
    const col = !has(x - 1, y) ? 1 : !has(x + 1, y) ? 3 : 2;
    const row = !has(x, y - 1) ? 1 : !has(x, y + 1) ? 3 : 2;
    map.put('Caminhos', x, y, key, row * 15 + col);
  }
}

const STONE = 'tilesets/interiores-pedra/paredes-piso.png';
const stone = (col, row) => row * 17 + col;

// Sala de pedra (interiores-pedra): parede do fundo com 4 tiles, bordas escuras e saída de 2 tiles embaixo.
export function stoneRoom(map, exitX) {
  const { width: w, height: h } = map;
  map.fill('Chao', 0, 0, w, h, STONE, stone(2, 2));
  map.block(0, 0, w, h);
  for (let x = 1; x < w - 1; x++) {
    map.put('Chao', x, 1, STONE, stone(2, 3));
    map.put('Chao', x, 2, STONE, stone(2, 4));
    map.put('Chao', x, 3, STONE, stone(2, 5));
  }
  for (let y = 4; y < h - 1; y++) for (let x = 1; x < w - 1; x++) {
    map.put('Chao', x, y, STONE, stone(7 + (x % 2), 13 + (y % 2)));
  }
  map.unblock(1, 4, w - 2, h - 5);
  for (const x of [exitX, exitX + 1]) map.put('Chao', x, h - 1, STONE, stone(7 + (x % 2), 13 + ((h - 1) % 2)));
  map.unblock(exitX, h - 1, 2, 1);
  map.door('mundo', `entrada-${map.name}`, exitX, h - 1, 2, 1);
  map.spawn('entrada', exitX + 1, h - 3);
}

const OBJ = 'tilesets/loja/objetos-interior.png';
// Móveis de loja/objetos-interior: [coluna, linha, largura, altura] na imagem e linhas sólidas na base.
export const FURNITURE = {
  estanteCheia: [0, 8, 3, 4, 2],
  estanteCheia2: [4, 8, 3, 4, 2],
  estanteVazia: [0, 12, 3, 4, 2],
  estanteVazia2: [4, 12, 3, 4, 2],
  mesaDupla: [0, 29, 4, 2, 1],
  mesaAzul: [8, 30, 2, 2, 1],
  mesa: [10, 31, 2, 2, 1],
  caixas: [0, 27, 3, 2, 1],
  vaso: [4, 33, 2, 2, 1]
};

export function furniture(map, kind, x, y, sub = 1) {
  const [col, row, w, h, solidRows] = FURNITURE[kind];
  map.paste('Decoracao', OBJ, col, row, w, h, x, y, { sub });
  map.block(x, y + h - solidRows, w, solidRows);
}

const SHOP_WALLS = 'tilesets/loja/paredes-interior.png';
const shopTile = (col, row) => row * 16 + col;

// Sala com paredes e piso da loja (paredes-interior): parede do fundo de 3 tiles e piso de madeira.
export function shopRoom(map, exitX) {
  const { width: w, height: h } = map;
  map.fill('Chao', 0, 0, w, h, SHOP_WALLS, shopTile(1, 1));
  for (let x = 1; x < w - 1; x++) {
    const col = x === 1 ? 1 : x === w - 2 ? 13 : 2 + ((x - 2) % 3);
    for (let r = 0; r < 3; r++) map.put('Chao', x, 1 + r, SHOP_WALLS, shopTile(col, 8 + r));
  }
  for (let y = 4; y < h - 1; y++) for (let x = 1; x < w - 1; x++) map.put('Chao', x, y, SHOP_WALLS, shopTile(9, 1 + (y % 4)));
  for (const x of [exitX, exitX + 1]) map.put('Chao', x, h - 1, SHOP_WALLS, shopTile(9, 1 + ((h - 1) % 4)));
  map.walkable([[1, 4, w - 2, h - 5], [exitX, h - 1, 2, 1]]);
  map.door('mundo', `entrada-${map.name}`, exitX, h - 1, 2, 1);
  map.spawn('entrada', exitX + 1, h - 3);
}
