// Vila 80×60: praça no centro, construções em volta e o templo ao sul.
import { GameMap } from '../lib/gamemap.mjs';
import { T, packMap, road, stampRel } from './common.mjs';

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
  { id: 'biblioteca', facade: 'loja', at: [14, 3], sign: 'ui/icones/icon62-1.png' },
  { id: 'academia', facade: 'loja', at: [53, 3], sign: 'ui/icones/icon30-1.png' },
  { id: 'casa', facade: 'casa', at: [3, 22] },
  { id: 'loja', facade: 'loja', at: [64, 23] },
  { id: 'veterinario', facade: 'casa', at: [4, 38] },
  { id: 'taberna', facade: 'loja', at: [55, 33], sign: 'ui/icones/icon67-1.png' },
  { id: 'templo', facade: 'templo', at: [30, 44] }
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

  // Praça de pedra, a estrada principal leste-oeste e a estrada norte-sul até o templo.
  map.fill('Caminhos', PLAZA.x, PLAZA.y, PLAZA.w, PLAZA.h, ...T.stone);
  road(map, 19, ROAD_Y + 1, 62, ROAD_Y + 1);
  road(map, ROAD_X, 12, ROAD_X, 42);
  road(map, 18, 15, 62, 15);

  const doors = {};
  for (const building of BUILDINGS) {
    const facade = FACADES[building.facade];
    const source = packMap(sourceRoot, facade.pack, facade.file);
    const [rx, ry, w, h] = facade.crop;
    const skip = name => (facade.skip?.test(name) ?? false) || (!!building.sign && /^sign$/i.test(name));
    const [ax, ay] = building.at;
    map.clearRect(ax, ay, w, h);
    map.fill('Chao', ax, ay, w, h, ...T.grass);
    stampRel(map, source, rx, ry, w, h, ax, ay, { skip, solid: facade.solid });

    const door = [ax + facade.door[0], ay + facade.door[1]];
    let front = [door[0], door[1] + 1];
    if (facade.gate) {
      // A cerca da casa é fechada: abre um portão embaixo da porta, com um caminho de pedra.
      const gate = [ax + facade.gate[0], ay + facade.gate[1]];
      map.clearRect(gate[0], gate[1], 1, 1);
      map.put('Chao', gate[0], gate[1], ...T.grass);
      map.unblock(gate[0], gate[1]);
      for (let y = front[1]; y <= gate[1]; y++) map.put('Caminhos', gate[0], y, ...T.plate);
      road(map, gate[0], gate[1] + 2, gate[0], gate[1] + 1, T.stone, 3);
      doors[building.id] = { door, front, outside: [gate[0], gate[1] + 2] };
    } else {
      doors[building.id] = { door, front, outside: [front[0], front[1] + 1] };
    }
    if (building.sign) map.image(building.sign, door[0] + 2, door[1]);

    map.door(building.id, 'entrada', door[0], front[1], 1, 1);
    map.spawn(`entrada-${building.id}`, front[0], front[1] + 1);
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
  // A praça por cima das estradas, para ficar inteira.
  map.fill('Caminhos', PLAZA.x, PLAZA.y, PLAZA.w, PLAZA.h, ...T.stone);

  map.spawn('spawn', ROAD_X, PLAZA.y + Math.floor(PLAZA.h / 2));

  // Arbustos floridos nos cantos da praça.
  [[PLAZA.x, PLAZA.y], [PLAZA.x + PLAZA.w - 1, PLAZA.y], [PLAZA.x, PLAZA.y + PLAZA.h - 1], [PLAZA.x + PLAZA.w - 1, PLAZA.y + PLAZA.h - 1]]
    .forEach(([x, y], i) => {
      map.image(`objects/arbustos/${BUSHES[i + 1]}.png`, x, y, { base: 6 });
      map.block(x, y);
    });

  // Bordas fechadas: árvores, arbustos e pedras sobre uma faixa de colisão de 2 tiles.
  map.block(0, 0, WIDTH, 2);
  map.block(0, HEIGHT - 2, WIDTH, 2);
  map.block(0, 0, 2, HEIGHT);
  map.block(WIDTH - 2, 0, 2, HEIGHT);
  let n = 0;
  for (let x = 1; x < WIDTH; x += 3) {
    map.image(`objects/arvores/${pick(TREES, n++)}.png`, x, 1, { base: 8 });
    map.image(`objects/arvores/${pick(TREES, n++)}.png`, x, HEIGHT - 1, { base: 8 });
  }
  for (let y = 4; y < HEIGHT - 2; y += 3) {
    map.image(`objects/arvores/${pick(TREES, n++)}.png`, 0, y, { base: 8 });
    map.image(`objects/arvores/${pick(TREES, n++)}.png`, WIDTH - 1, y, { base: 8 });
  }

  // Árvores, arbustos e pedras espalhados, fora das estradas e das construções.
  const occupied = (x, y) => {
    for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) {
      const tx = x + i, ty = y + j;
      if (map.collision[ty * WIDTH + tx]) return true;
      if (map.layers.get('Caminhos').some(l => l[ty * WIDTH + tx])) return true;
    }
    return BUILDINGS.some(b => {
      const [, , w, h] = FACADES[b.facade].crop;
      return x >= b.at[0] - 1 && x <= b.at[0] + w && y >= b.at[1] - 1 && y <= b.at[1] + h;
    });
  };
  for (let i = 0; i < 260; i++) {
    const x = 3 + Math.abs(Math.sin(i * 7.31) * 9973 | 0) % (WIDTH - 6);
    const y = 3 + Math.abs(Math.cos(i * 3.17) * 7919 | 0) % (HEIGHT - 6);
    if (occupied(x, y)) continue;
    const kind = i % 5;
    if (kind < 2) map.image(`objects/arvores/${pick(TREES, i)}.png`, x, y, { base: 8 });
    else if (kind < 4) map.image(`objects/arbustos/${pick(BUSHES, i)}.png`, x, y, { base: 6 });
    else map.image(`objects/pedras/${pick(ROCKS, i)}.png`, x, y, { base: 6 });
    map.block(x, y);
  }

  // Moradores e guardas andando entre a praça e as estradas.
  const routes = [
    ['morador', [[34, ROAD_Y + 1], [20, ROAD_Y + 1], [20, 16], [34, 16]]],
    ['guarda', [[46, ROAD_Y + 1], [60, ROAD_Y + 1], [60, 16], [46, 16]]],
    ['morador', [[ROAD_X - 1, 36], [ROAD_X - 1, 48], [ROAD_X + 1, 48], [ROAD_X + 1, 36]]],
    ['guarda', [[35, 25], [45, 25], [45, 33], [35, 33]]]
  ];
  routes.forEach(([id, points], i) => {
    const name = `rota-${id}-${i + 1}`;
    map.route(name, [...points, points[0]]);
    map.npc(id, points[0][0], points[0][1], { rota: name });
  });

  return map;
}
