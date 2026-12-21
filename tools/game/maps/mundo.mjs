// Vila 80×60: praça no centro, construções em volta e o templo ao sul.
import { GameMap } from '../lib/gamemap.mjs';
import { T, area, edgeRoads, furniture, packMap, road, stampRel } from './common.mjs';

export const WIDTH = 80;
export const HEIGHT = 60;

// Recortes dos .tmx dos pacotes usados como fachada. door = porta (sólida); front = tile em frente, por onde se entra.
const FACADES = {
  casa: {
    pack: 'casa', file: 'Exterior.tmx', crop: [6, 1, 14, 14], door: [9, 8], gate: [9, 12],
    solid: /^house_wall$|^fence$/i
  },
  loja: {
    pack: 'vidreiro', file: 'Exterior.tmx', crop: [5, 2, 13, 12], door: [5, 9],
    skip: /^walls_grass$|^grass_details$/i,
    solid: /^walls$|^supplies$|^tent$|^barrel$|^cart$|^sign$/i
  },
  templo: {
    pack: 'templo', file: 'Ruined_temple_exterior.tmx', crop: [2, 0, 19, 14], door: [9, 8],
    solid: /^house$|^bricks$|^statues$|^columns$/i
  }
};

// Construção → fachada, posição do recorte no mundo e placa (ícone ao lado da porta).
export const BUILDINGS = [
  { id: 'biblioteca', name: 'Biblioteca', facade: 'loja', at: [14, 3], sign: 'ui/icones/icon62-1.png' },
  { id: 'academia', name: 'Academia', facade: 'loja', at: [53, 3], sign: 'ui/icones/icon30-1.png' },
  { id: 'casa', name: 'Casa', facade: 'casa', at: [3, 22] },
  { id: 'loja', name: 'Shopping', facade: 'loja', at: [64, 23] },
  { id: 'veterinario', name: 'Veterinário', facade: 'casa', at: [4, 38] },
  { id: 'taberna', name: 'Taberna', facade: 'loja', at: [55, 33], sign: 'ui/icones/icon67-1.png' },
  { id: 'templo', name: 'Templo', facade: 'templo', at: [30, 44] }
];

const PLAZA = { x: 33, y: 24, w: 14, h: 11 };
const ROAD_Y = 29;
const ROAD_X = 40;

const TREES = ['tree1', 'tree2', 'tree3', 'moss-tree1', 'moss-tree2', 'fruit-tree1', 'fruit-tree2', 'autumn-tree1', 'flower-tree1'];
const BUSHES = ['bush-simple1-1', 'bush-pink-flowers1', 'bush-red-flowers2', 'bush-blue-flowers1', 'bush-orange-flowers3'];
const ROCKS = ['rock1-1', 'rock1-3', 'rock2-2', 'rock2-4'];

// Ruído estável: o mesmo mapa sai a cada execução.
const pick = (list, n) => list[Math.abs(Math.sin(n * 12.9898) * 43758.5453 | 0) % list.length];

export function build(sourceRoot, gameRoot) {
  const map = new GameMap('mundo', WIDTH, HEIGHT, gameRoot);
  map.fill('Chao', 0, 0, WIDTH, HEIGHT, ...T.grass);

  // Praça, a estrada leste-oeste, a norte-sul até o templo e a do norte.
  area(map, PLAZA.x, PLAZA.y, PLAZA.w, PLAZA.h);
  road(map, 19, ROAD_Y + 1, 62, ROAD_Y + 1);
  road(map, ROAD_X, 12, ROAD_X, 42);
  road(map, 18, 15, 62, 15);

  const doors = {};
  const footprints = [];
  for (const building of BUILDINGS) {
    const facade = FACADES[building.facade];
    const source = packMap(sourceRoot, facade.pack, facade.file);
    const [rx, ry, w, h] = facade.crop;
    const skip = name => (facade.skip?.test(name) ?? false) || (!!building.sign && /^sign$/i.test(name));
    const [ax, ay] = building.at;
    footprints.push([ax, ay, w, h]);
    map.clearRect(ax, ay, w, h);
    map.fill('Chao', ax, ay, w, h, ...T.grass);
    stampRel(map, source, rx, ry, w, h, ax, ay, { skip, solid: facade.solid });

    const door = [ax + facade.door[0], ay + facade.door[1]];
    const front = [door[0], door[1] + 1];
    if (facade.gate) {
      // A cerca da casa é fechada: abre um portão embaixo da porta, com um caminho de pedra.
      const gate = [ax + facade.gate[0], ay + facade.gate[1]];
      map.clearRect(gate[0], gate[1], 1, 1);
      map.put('Chao', gate[0], gate[1], ...T.grass);
      map.unblock(gate[0], gate[1]);
      for (let y = front[1]; y <= gate[1]; y++) map.put('Caminhos', gate[0], y, ...T.plate);
      road(map, gate[0], gate[1] + 2, gate[0], gate[1] + 1);
      doors[building.id] = { door, front, outside: [gate[0], gate[1] + 2] };
    } else {
      doors[building.id] = { door, front, outside: [front[0], front[1] + 1] };
    }
    if (building.sign) map.image(building.sign, door[0] + 2, door[1]);

    // O tile em frente à porta (e os vizinhos, nos degraus do templo) é sempre andável.
    map.unblock(front[0] - 1, front[1], 3, 1);
    // A porta é o próprio tile da porta: o jogador chega perto e aperta E.
    map.door(building.id, 'entrada', door[0], door[1], 1, 1);
    map.spawn(`entrada-${building.id}`, front[0], front[1] + 1);
    map.label(building.name, ax + w / 2, ay + 1);
  }

  // Liga cada construção às estradas, contornando as casas (todas as portas ficam embaixo).
  const { biblioteca, academia, casa, loja, veterinario, taberna, templo } = doors;
  road(map, biblioteca.outside[0], biblioteca.outside[1], biblioteca.outside[0], 15);
  road(map, academia.outside[0], academia.outside[1], academia.outside[0], 15);
  road(map, casa.outside[0], casa.outside[1], 19, ROAD_Y + 1);
  road(map, loja.outside[0], loja.outside[1], 62, ROAD_Y + 1);
  road(map, veterinario.outside[0], veterinario.outside[1], 21, 40);
  road(map, 21, 40, ROAD_X, 40);
  road(map, taberna.outside[0], taberna.outside[1], 52, 40);
  road(map, 52, 40, ROAD_X, 40);
  road(map, ROAD_X, 42, 26, 42);
  road(map, 26, 42, 26, 55);
  road(map, 26, 55, templo.front[0], 55);
  road(map, templo.front[0], 55, templo.front[0], templo.front[1]);

  // As estradas não passam por dentro das fachadas.
  const inFootprint = (x, y) => footprints.some(([fx, fy, fw, fh]) => x >= fx && x < fx + fw && y >= fy && y < fy + fh);
  edgeRoads(map, (x, y) => !inFootprint(x, y));
  const isRoad = (x, y) => map.roads.has(`${x},${y}`) && !inFootprint(x, y);

  map.spawn('spawn', ROAD_X, PLAZA.y + Math.floor(PLAZA.h / 2));

  // Praça: arbustos floridos nos cantos e caixotes da feira.
  [[PLAZA.x, PLAZA.y], [PLAZA.x + PLAZA.w - 1, PLAZA.y], [PLAZA.x, PLAZA.y + PLAZA.h - 1], [PLAZA.x + PLAZA.w - 1, PLAZA.y + PLAZA.h - 1]]
    .forEach(([x, y], i) => {
      map.image(`objects/arbustos/${BUSHES[i + 1]}.png`, x, y, { base: 6 });
      map.block(x, y);
    });
  furniture(map, 'caixas', PLAZA.x + 1, PLAZA.y + 1, 2);
  furniture(map, 'vaso', PLAZA.x + PLAZA.w - 3, PLAZA.y + 1, 2);

  // Bordas fechadas: uma faixa de colisão de 2 tiles com árvores espaçadas e arbustos e pedras entre elas.
  map.block(0, 0, WIDTH, 2);
  map.block(0, HEIGHT - 2, WIDTH, 2);
  map.block(0, 0, 2, HEIGHT);
  map.block(WIDTH - 2, 0, 2, HEIGHT);
  const placed = [];
  const put = (kind, x, y, n) => {
    const list = kind === 'arvores' ? TREES : kind === 'arbustos' ? BUSHES : ROCKS;
    map.image(`objects/${kind}/${pick(list, n)}.png`, x, y, { base: kind === 'arvores' ? 8 : 6 });
    placed.push([x, y]);
  };
  let n = 0;
  for (let x = 2; x < WIDTH - 1; x += 5) {
    put('arvores', x, 1, n++);
    put('arvores', x, HEIGHT - 1, n++);
    put(n % 2 ? 'arbustos' : 'pedras', x + 2, 0, n++);
  }
  for (let y = 6; y < HEIGHT - 3; y += 5) {
    put('arvores', 0, y, n++);
    put('arvores', WIDTH - 1, y, n++);
    put('arbustos', 1, y + 2, n++);
    put('pedras', WIDTH - 2, y + 2, n++);
  }

  // Vegetação espalhada com distância mínima entre os objetos (nada de aglomerados).
  const free = (x, y, gap) => {
    for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) {
      const tx = x + i, ty = y + j;
      if (map.collision[ty * WIDTH + tx] || isRoad(tx, ty)) return false;
    }
    if (inFootprint(x, y) || footprints.some(([fx, fy, fw, fh]) => x >= fx - 1 && x <= fx + fw && y >= fy - 1 && y <= fy + fh)) return false;
    return placed.every(([px, py]) => Math.hypot(px - x, py - y) >= gap);
  };
  let accepted = 0;
  for (let i = 0; i < 2000 && accepted < 55; i++) {
    const x = 4 + (Math.abs(Math.sin(i * 7.31) * 9973 | 0) % (WIDTH - 8));
    const y = 4 + (Math.abs(Math.cos(i * 3.17) * 7919 | 0) % (HEIGHT - 8));
    if (!free(x, y, 5)) continue;
    const kind = accepted % 4 === 3 ? 'pedras' : accepted % 4 === 2 ? 'arbustos' : 'arvores';
    put(kind, x, y, i);
    map.block(x, y);
    accepted++;
  }

  // Margens das estradas: flores e arbustos baixos a cada tanto, sem bloquear a passagem.
  let k = 0;
  for (const cell of map.roads) {
    const [x, y] = cell.split(',').map(Number);
    if (!isRoad(x, y) || inFootprint(x, y)) continue;
    for (const [dx, dy] of [[0, -1], [0, 1], [-1, 0], [1, 0]]) {
      const ex = x + dx, ey = y + dy;
      if (isRoad(ex, ey) || map.collision[ey * WIDTH + ex] || inFootprint(ex, ey)) continue;
      if ((ex * 7 + ey * 13) % 23 !== 0 || placed.some(([px, py]) => Math.hypot(px - ex, py - ey) < 3)) continue;
      put('arbustos', ex, ey, k++);
      map.block(ex, ey);
    }
  }

  return map;
}
