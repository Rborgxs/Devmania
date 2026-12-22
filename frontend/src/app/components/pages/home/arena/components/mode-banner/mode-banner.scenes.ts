// Cenas em pixel-art dos banners da Arena, numa grade de 48×40. Cada camada é uma cor e uma lista de
// retângulos [x, y, largura, altura]; a ordem é a de pintura (fundo → frente). `cls` liga uma animação leve.
export type BannerMode = 'Fit' | 'Fix' | 'Style' | 'Torneio';
export type Px = readonly [number, number, number, number];

export interface BannerLayer {
  fill: string;
  rects: readonly Px[];
  cls?: 'spark' | 'bob' | 'flag' | 'glint';
}

export interface BannerScene {
  sky: readonly [string, string];
  layers: readonly BannerLayer[];
}

export const BANNER_WIDTH = 48;
export const BANNER_HEIGHT = 40;

// Diagonal de quadrados (lâmina, cabo): n passos de `size`, andando dx a cada passo.
function diagonal(x: number, y: number, steps: number, size: number, dx = 1): Px[] {
  return Array.from({ length: steps }, (_, i) => [x + i * size * dx, y + i * size, size, size] as const);
}

// Fit: um guerreiro erguendo blocos de código numa torre que sobe.
const FIT: BannerScene = {
  sky: ['#0e2618', '#2d6a3c'],
  layers: [
    { fill: '#c8f5c0', cls: 'spark', rects: [[5, 3, 1, 1], [12, 6, 1, 1], [40, 4, 1, 1], [33, 2, 1, 1], [44, 9, 1, 1]] },
    { fill: '#18402a', rects: [[0, 20, 48, 20], [0, 17, 10, 3], [6, 15, 8, 2], [30, 16, 12, 4], [36, 14, 6, 2], [40, 18, 8, 2]] },
    { fill: '#102a1c', rects: [[0, 26, 48, 14], [0, 24, 14, 2], [34, 23, 14, 3]] },
    // Torre: três blocos { } empilhados.
    { fill: '#3e9a4a', rects: [[26, 22, 10, 4], [27, 18, 9, 4], [26, 14, 10, 4]] },
    { fill: '#6fd46f', rects: [[26, 22, 10, 1], [27, 18, 9, 1], [26, 14, 10, 1]] },
    { fill: '#0f2a18', rects: [[28, 23, 1, 2], [33, 23, 1, 2], [29, 19, 1, 2], [34, 19, 1, 2], [28, 15, 1, 2], [33, 15, 1, 2]] },
    // O bloco que está subindo.
    { fill: '#6fd46f', cls: 'bob', rects: [[27, 7, 9, 4]] },
    { fill: '#b8f5a8', cls: 'bob', rects: [[27, 7, 9, 1]] },
    { fill: '#0f2a18', cls: 'bob', rects: [[29, 8, 1, 2], [34, 8, 1, 2]] },
    // Guerreiro de braços erguidos.
    { fill: '#c0c8d0', rects: [[17, 15, 4, 3], [15, 13, 1, 5], [22, 13, 1, 5]] },
    { fill: '#1d2a22', rects: [[18, 16, 3, 1], [17, 23, 1, 3], [20, 23, 1, 3]] },
    { fill: '#2f7d3a', rects: [[16, 18, 6, 5]] },
    { fill: '#e0b84a', rects: [[18, 19, 2, 1]] }
  ]
};

// Fix: um bug gigante atravessado por uma espada.
const FIX: BannerScene = {
  sky: ['#08132a', '#22407a'],
  layers: [
    { fill: '#e8eefc', rects: [[39, 3, 3, 1], [38, 4, 5, 3], [39, 7, 3, 1]] },
    { fill: '#cfe0ff', cls: 'spark', rects: [[6, 4, 1, 1], [14, 2, 1, 1], [24, 5, 1, 1], [45, 12, 1, 1], [3, 12, 1, 1]] },
    { fill: '#142650', rects: [[0, 24, 48, 16], [0, 22, 16, 2], [28, 21, 20, 3]] },
    // Pernas e antenas.
    { fill: '#1a1026', rects: [
      [14, 14, 4, 1], [13, 15, 1, 2], [14, 18, 4, 1], [13, 19, 1, 2], [30, 14, 4, 1], [34, 15, 1, 2],
      [30, 18, 4, 1], [34, 19, 1, 2], [15, 22, 3, 1], [14, 23, 1, 2], [30, 22, 3, 1], [33, 23, 1, 2],
      [19, 4, 1, 3], [28, 4, 1, 3], [18, 3, 1, 1], [29, 3, 1, 1]
    ] },
    { fill: '#3a2552', rects: [[18, 12, 12, 12], [17, 14, 14, 8], [20, 10, 8, 2]] },
    { fill: '#5b8fe0', rects: [[18, 15, 12, 1], [18, 19, 12, 1]] },
    { fill: '#2a1a3d', rects: [[20, 7, 8, 4]] },
    { fill: '#ff5050', cls: 'glint', rects: [[21, 8, 2, 1], [25, 8, 2, 1]] },
    // Espada: cabo, guarda e lâmina atravessando o bug.
    { fill: '#6b3e1f', rects: diagonal(4, 0, 2, 2) },
    { fill: '#e0b84a', rects: [[10, 0, 2, 2], [8, 2, 2, 2], [6, 4, 2, 2], [4, 6, 2, 2]] },
    { fill: '#dbe6f5', rects: diagonal(8, 4, 14, 2) },
    { fill: '#ffffff', rects: diagonal(8, 4, 14, 2).map(([x, y]) => [x, y, 1, 1] as const) },
    { fill: '#ffd76a', cls: 'spark', rects: [[16, 10, 1, 1], [31, 11, 1, 1], [22, 25, 1, 1], [29, 24, 1, 1], [13, 17, 1, 1], [35, 27, 1, 1]] }
  ]
};

// Style: pincel e moldura pintando uma janela de layout.
const STYLE: BannerScene = {
  sky: ['#1a0d2e', '#4e2f7e'],
  layers: [
    { fill: '#f3e6ff', cls: 'spark', rects: [[6, 6, 1, 1], [42, 14, 1, 1], [8, 14, 1, 1], [40, 24, 1, 1], [3, 2, 1, 1]] },
    { fill: '#2a1748', rects: [[0, 22, 48, 18], [2, 18, 6, 4], [10, 20, 5, 2], [38, 17, 7, 5], [44, 20, 4, 2]] },
    { fill: '#170c28', rects: [[0, 30, 48, 10]] },
    // Cavalete e moldura.
    { fill: '#6b4a2a', rects: [[13, 24, 1, 8], [34, 24, 1, 8], [23, 24, 2, 7]] },
    { fill: '#8a5a2e', rects: [[11, 4, 26, 21]] },
    { fill: '#efe6ff', rects: [[12, 5, 24, 19]] },
    // A janela de layout: barra de título, menu lateral e blocos de conteúdo.
    { fill: '#a77ef0', rects: [[12, 5, 24, 3], [20, 20, 6, 2]] },
    { fill: '#ff6b6b', rects: [[13, 6, 1, 1]] },
    { fill: '#ffd166', rects: [[15, 6, 1, 1]] },
    { fill: '#6fd46f', rects: [[17, 6, 1, 1]] },
    { fill: '#c9b3f5', rects: [[13, 9, 6, 14]] },
    { fill: '#7a5ab8', rects: [[20, 9, 15, 3]] },
    { fill: '#d9c9fa', rects: [[20, 13, 15, 1], [20, 15, 12, 1], [20, 17, 14, 1]] },
    // A pincelada sendo feita.
    { fill: '#a77ef0', cls: 'glint', rects: [[27, 20, 8, 2]] },
    // Pincel: cabo, virola e cerdas.
    { fill: '#d9b382', rects: diagonal(44, 2, 6, 1, -1) },
    { fill: '#c0c8d0', rects: [[37, 8, 2, 2]] },
    { fill: '#a77ef0', rects: [[35, 10, 2, 2], [34, 12, 1, 1]] }
  ]
};

// Torneio: arena com estandartes, troféu e louros.
const TOURNAMENT: BannerScene = {
  sky: ['#2a1406', '#c27a2c'],
  layers: [
    { fill: '#ffe9a8', cls: 'spark', rects: [[4, 3, 1, 1], [24, 2, 1, 1], [44, 2, 1, 1], [12, 7, 1, 1], [36, 6, 1, 1]] },
    // Muralha da arena com ameias e arcos.
    { fill: '#5a3418', rects: [
      [0, 16, 48, 10], [0, 14, 3, 2], [5, 14, 3, 2], [10, 14, 3, 2], [15, 14, 3, 2],
      [30, 14, 3, 2], [35, 14, 3, 2], [40, 14, 3, 2], [45, 14, 3, 2]
    ] },
    { fill: '#2e180a', rects: [[3, 19, 3, 5], [9, 19, 3, 5], [36, 19, 3, 5], [42, 19, 3, 5]] },
    { fill: '#3a2210', rects: [[0, 26, 48, 14]] },
    // Mastros e estandartes.
    { fill: '#3a2a1a', rects: [[6, 4, 1, 10], [41, 4, 1, 10]] },
    { fill: '#b8322a', cls: 'flag', rects: [[7, 4, 5, 3], [7, 7, 4, 1]] },
    { fill: '#b8322a', cls: 'flag', rects: [[42, 4, 5, 3], [42, 7, 4, 1]] },
    { fill: '#e0b84a', cls: 'flag', rects: [[7, 4, 5, 1]] },
    { fill: '#e0b84a', cls: 'flag', rects: [[42, 4, 5, 1]] },
    // Louros dos dois lados do troféu.
    { fill: '#3a7a30', rects: [[15, 10, 1, 10], [32, 10, 1, 10]] },
    { fill: '#5aa548', rects: [
      [14, 10, 2, 1], [13, 12, 2, 1], [13, 14, 2, 1], [14, 16, 2, 1], [15, 18, 2, 1],
      [32, 10, 2, 1], [33, 12, 2, 1], [33, 14, 2, 1], [32, 16, 2, 1], [31, 18, 2, 1]
    ] },
    // Troféu.
    { fill: '#e0b84a', rects: [
      [19, 8, 10, 6], [20, 14, 8, 1], [22, 15, 4, 2], [23, 17, 2, 2], [20, 19, 8, 2],
      [17, 9, 2, 1], [17, 10, 1, 3], [18, 12, 1, 1], [29, 9, 2, 1], [30, 10, 1, 3], [29, 12, 1, 1]
    ] },
    { fill: '#8a5a1a', rects: [[19, 21, 10, 1], [20, 8, 8, 1]] },
    { fill: '#fff0b8', cls: 'glint', rects: [[21, 9, 1, 4]] }
  ]
};

export const BANNER_SCENES: Record<BannerMode, BannerScene> = { Fit: FIT, Fix: FIX, Style: STYLE, Torneio: TOURNAMENT };
