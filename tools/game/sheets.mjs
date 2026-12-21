// Grade de cada folha de personagem, conferida abrindo as imagens. O manifest.json sai daqui.
// rows: a direção de cada linha (folhas direcionais); sem rows, os quadros vão em sequência a partir de start.
const CHARACTER_ROWS = ['baixo', 'esquerda', 'direita', 'cima'];
const ANIMAL_ROWS = ['baixo', 'cima', 'esquerda', 'direita'];

const skin = (id, idle) => ({
  id,
  frame: 64,
  anims: {
    idle: { file: `characters/skins/${id}/idle.png`, frames: idle, rows: CHARACTER_ROWS },
    walk: { file: `characters/skins/${id}/walk.png`, frames: 6, rows: CHARACTER_ROWS },
    run: { file: `characters/skins/${id}/run.png`, frames: 8, rows: CHARACTER_ROWS }
  }
});

export const SKINS = [1, 2, 3].flatMap(n => [skin(`cavaleiro-${n}`, 12), skin(`monstro-${n}`, 4), skin(`orc-${n}`, 4)]);

const cultist = id => ({
  id,
  frame: 32,
  anims: {
    idle: { file: `characters/inimigos/${id}/idle.png`, frames: 12, rows: CHARACTER_ROWS },
    walk: { file: `characters/inimigos/${id}/walk.png`, frames: 6, rows: CHARACTER_ROWS },
    reza: { file: `characters/inimigos/${id}/reza.png`, frames: 12, start: 0 }
  }
});

export const NPCS = [
  ...['morador', 'guarda'].map(id => ({
    id,
    frame: 64,
    anims: {
      idle: { file: `characters/npcs/${id}/idle.png`, frames: 12, rows: CHARACTER_ROWS },
      walk: { file: `characters/npcs/${id}/walk.png`, frames: 6, rows: CHARACTER_ROWS }
    }
  })),
  {
    id: 'bibliotecario',
    frame: 48,
    anims: {
      idle: { file: 'characters/npcs/bibliotecario/idle.png', frames: 12 },
      escrevendo: { file: 'characters/npcs/bibliotecario/escrevendo.png', frames: 4 }
    }
  },
  {
    id: 'explorador',
    frame: 32,
    anims: {
      idle: { file: 'characters/npcs/explorador/idle.png', frames: 10 },
      explorando: { file: 'characters/npcs/explorador/explorando.png', frames: 10 }
    }
  },
  { id: 'vendedor', frame: 32, anims: { idle: { file: 'characters/npcs/vendedor/vendedor.png', frames: 12 } } },
  { id: 'cliente', frame: 32, anims: { idle: { file: 'characters/npcs/cliente/cliente.png', frames: 12 } } },
  {
    id: 'mestre-vidreiro',
    frame: [64, 80],
    anims: {
      idle: { file: 'characters/npcs/mestre-vidreiro/idle.png', frames: 12 },
      trabalhando: { file: 'characters/npcs/mestre-vidreiro/trabalhando.png', frames: 33 }
    }
  }
];

export const INIMIGOS = [
  ...[1, 2, 3, 4, 5, 6].map(n => cultist(`cultista-${n}`)),
  {
    id: 'lider',
    frame: 32,
    anims: {
      idle: { file: 'characters/inimigos/lider/idle.png', frames: 12, rows: CHARACTER_ROWS },
      walk: { file: 'characters/inimigos/lider/walk.png', frames: 6, rows: CHARACTER_ROWS },
      invoca: { file: 'characters/inimigos/lider/invoca.png', frames: 14 }
    }
  },
  // O fantasma aparece (linhas 0 e 1), flutua (linha 2) e some (linha 3): o jogo usa só a linha 2.
  { id: 'fantasma', frame: [96, 128], anims: { idle: { file: 'characters/inimigos/fantasma/fantasma.png', frames: 5, start: 10 } } }
];

const animal = (id, frame) => ({
  id,
  frame,
  anims: {
    idle: { file: `pets/${id}.png`, frames: 6, rows: ANIMAL_ROWS },
    walk: { file: `pets/${id}.png`, frames: 4, rows: ANIMAL_ROWS, rowOffset: 4 }
  }
});

export const PETS = [
  animal('touro', 64), animal('bezerro', 64), animal('pintinho', 16), animal('cordeiro', 32),
  animal('porquinho', 32), animal('galo', 32), animal('ovelha', 32), animal('peru', 32),
  // O "gato" do pacote é um vaso que vira gato: usamos as 5 últimas linhas (o gato já formado).
  { id: 'gato', frame: 32, anims: { idle: { file: 'pets/gato.png', frames: 15, start: 39 }, walk: { file: 'pets/gato.png', frames: 15, start: 39 } } }
];

// Objetos animados soltos (o livro mágico da Biblioteca).
export const OBJECTS = [
  {
    id: 'livro',
    frame: 272,
    scale: 0.12,
    anims: {
      abrir: { file: 'objects/livro/abrir.png', frames: 12 },
      'virar-esquerda': { file: 'objects/livro/virar-esquerda.png', frames: 16 },
      'virar-direita': { file: 'objects/livro/virar-direita.png', frames: 16 }
    }
  }
];

// Contagem de quadros esperada das skins, conferida contra a largura de cada folha.
export const EXPECTED_SKIN_FRAMES = { cavaleiro: { idle: 12, walk: 6, run: 8 }, monstro: { idle: 4, walk: 6, run: 8 }, orc: { idle: 4, walk: 6, run: 8 } };
