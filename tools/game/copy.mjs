// Copia de assets/craftpix/ para frontend/public/game/ só os PNGs listados aqui.
import { copyFileSync, existsSync, mkdirSync, readdirSync, rmSync } from 'node:fs';
import { basename, dirname, join } from 'node:path';
import { pngSize } from './lib/png.mjs';

const SKINS = [
  ['cavaleiro', 'cavaleiro/PNG/Swordsman_lvl{n}/With_shadow/Swordsman_lvl{n}_{Anim}_with_shadow.png'],
  ['monstro', 'vampiro/PNG/Vampires{n}/With_shadow/Vampires{n}_{Anim}_with_shadow.png'],
  ['orc', 'orc/PNG/Orc{n}/With_shadow/orc{n}_{anim}_with_shadow.png']
];

const ANIMS = ['idle', 'walk', 'run'];
const cap = s => s[0].toUpperCase() + s.slice(1);

export function copyTable() {
  const files = [];
  const add = (from, to) => files.push({ from, to });

  for (const [family, pattern] of SKINS) {
    for (const n of [1, 2, 3]) {
      for (const anim of ANIMS) {
        add(pattern.replaceAll('{n}', n).replace('{Anim}', cap(anim)).replace('{anim}', anim),
          `characters/skins/${family}-${n}/${anim}.png`);
      }
    }
  }

  for (const [id, folder] of [['morador', 'Unarmed'], ['guarda', 'Sword']]) {
    for (const anim of ['idle', 'walk']) {
      add(`personagem-base/PNG/${folder}/With_shadow/${folder}_${cap(anim)}_with_shadow.png`, `characters/npcs/${id}/${anim}.png`);
    }
  }
  add('templo/PNG/Discoverer1_idle.png', 'characters/npcs/bibliotecario/idle.png');
  add('templo/PNG/Discoverer1_writing.png', 'characters/npcs/bibliotecario/escrevendo.png');
  add('templo/PNG/Discoverer2_Idle.png', 'characters/npcs/explorador/idle.png');
  add('templo/PNG/Discoverer2_exploring.png', 'characters/npcs/explorador/explorando.png');
  add('vidreiro/PNG/Seller.png', 'characters/npcs/vendedor/vendedor.png');
  add('vidreiro/PNG/Master_Idle.png', 'characters/npcs/mestre-vidreiro/idle.png');
  add('vidreiro/PNG/Master.png', 'characters/npcs/mestre-vidreiro/trabalhando.png');
  add('vidreiro/PNG/Customer.png', 'characters/npcs/cliente/cliente.png');

  for (let n = 1; n <= 6; n++) {
    for (const [anim, file] of [['idle', 'Idle'], ['walk', 'Walk'], ['reza', 'Pray']]) {
      add(`templo/PNG/Cultist${n}_${file}.png`, `characters/inimigos/cultista-${n}/${anim}.png`);
    }
  }
  for (const [anim, file] of [['idle', 'Idle'], ['walk', 'Walk'], ['invoca', 'summon']]) {
    add(`templo/PNG/Leader_${file}.png`, `characters/inimigos/lider/${anim}.png`);
  }
  add('templo/PNG/Ghost.png', 'characters/inimigos/fantasma/fantasma.png');

  for (const [id, file] of [['touro', 'Bull'], ['bezerro', 'Calf'], ['pintinho', 'Chick'], ['cordeiro', 'Lamb'],
    ['porquinho', 'Piglet'], ['galo', 'Rooster'], ['ovelha', 'Sheep'], ['peru', 'Turkey']]) {
    add(`animais/PNG/With_shadow/${file}_animation_with_shadow.png`, `pets/${id}.png`);
  }
  add('casa/PNG/cat_animation.png', 'pets/gato.png');

  add('estradas/PNG_Tiled/Ground_grass.png', 'tilesets/mundo/grama.png');
  for (let n = 1; n <= 5; n++) {
    add(`estradas/PNG_Tiled/Road${n}.png`, `tilesets/mundo/estrada-${n}.png`);
    add(`estradas/PNG_Tiled/Road${n}_grass.png`, `tilesets/mundo/estrada-${n}-grama.png`);
    add(`estradas/PNG_Tiled/Road${n}_ground.png`, `tilesets/mundo/estrada-${n}-terra.png`);
  }
  add('plantas/PNG/Plants.png', 'tilesets/mundo/plantas.png');
  add('plantas/PNG/Supplies.png', 'tilesets/mundo/suprimentos.png');

  const group = (pack, folder, pairs) => pairs.forEach(([from, to]) => add(`${pack}/PNG/${from}.png`, `tilesets/${folder}/${to}.png`));
  group('casa', 'casa', [['exterior', 'exterior'], ['Interior', 'interior'], ['walls_floor', 'paredes-piso'],
    ['house_details', 'detalhes-casa'], ['ground_grass_details', 'grama-detalhes'], ['Doors_windows_animation', 'portas-janelas'],
    ['Smoke_animation', 'fumaca'], ['Trees_animation', 'arvores-animadas'], ['bird_fly_animation', 'passaro-voa'],
    ['bird_jump_animation', 'passaro-pula']]);
  group('vidreiro', 'loja', [['Exterior_house', 'exterior'], ['Walls_street', 'paredes-rua'], ['Walls_interior', 'paredes-interior'],
    ['Interior_objects', 'objetos-interior'], ['Doors_windows_animations', 'portas-janelas'], ['Forge', 'forja'],
    ['Light_animation', 'luz'], ['Decorative_cracks', 'rachaduras']]);
  group('templo', 'templo', [['Tiles_exterior', 'chao-exterior'], ['Walls_floor', 'paredes-piso'], ['Objects_interior', 'objetos-interior'],
    ['Exterior_objects', 'objetos-exterior'], ['Water_coasts', 'agua'], ['Spikes', 'espinhos'], ['Lever', 'alavanca'],
    ['Fire_animation', 'fogo'], ['blades_trap', 'laminas'], ['lattice', 'grade']]);
  // Fora da lista original: o piso e as árvores dos mapas do templo usam estes tilesets.
  group('templo', 'templo', [['Decorative_cracks_interior', 'rachaduras-interior'], ['Decorative_cracks_exterior', 'rachaduras-exterior'],
    ['Trees_grass_alternative_fit', 'arvores-grama']]);
  // "Сhest.png" tem um С cirílico, que a extração costuma corromper ("ðíhest.png"): acha pelo final do nome.
  files.push({ match: { dir: 'templo/PNG', regex: /hest\.png$/i }, to: 'tilesets/templo/bau.png' });
  group('masmorra', 'interiores-pedra', [['walls_floor', 'paredes-piso'], ['Objects', 'objetos'],
    ['doors_lever_chest_animation', 'portas-bau'], ['fire_animation', 'fogo'], ['fire_animation2', 'fogo-2'],
    ['trap_animation', 'armadilha'], ['Water_coasts_animation', 'agua']]);

  add('livro-magico/PNG/Open_book.png', 'objects/livro/abrir.png');
  add('livro-magico/PNG/Turning_pages_left.png', 'objects/livro/virar-esquerda.png');
  add('livro-magico/PNG/Turning_pages_right.png', 'objects/livro/virar-direita.png');

  const folder = (from, to, keep = () => true) => files.push({ folder: from, to, keep });
  folder('arvores/PNG/Assets_separately/Trees_shadow', 'objects/arvores');
  folder('arbustos/PNG/Assets_shadow', 'objects/arbustos');
  folder('pedras/PNG/Objects_separately', 'objects/pedras', name => !/_no_shadow\.png$/i.test(name));
  folder('ui-rpg/PNG', 'ui/rpg');
  folder('icones/PNG/Separately', 'ui/icones');
  folder('icones/PNG/Big_icons_for_Shop', 'ui/icones-loja');
  return files;
}

// Nomes em minúsculas, sem espaços nem acentos.
export function cleanName(name) {
  return name
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/_with_shadow|_shadow(?=\.png$)/g, '')
    .replace(/[\s_]+/g, '-')
    .replace(/[^a-z0-9.-]/g, '')
    .replace(/-+/g, '-');
}

function findEquivalent(sourceRoot, relative) {
  // Procura no mesmo pacote um PNG com o mesmo nome, sem diferenciar maiúsculas e sombras.
  const pack = relative.split('/')[0];
  const wanted = basename(relative).toLowerCase().replace(/_with_shadow|_shadow/g, '');
  const stack = [join(sourceRoot, pack)];
  while (stack.length) {
    const dir = stack.pop();
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      if (entry.name === '__MACOSX') continue;
      const full = join(dir, entry.name);
      if (entry.isDirectory()) stack.push(full);
      else if (entry.name.toLowerCase().replace(/_with_shadow|_shadow/g, '') === wanted) return full;
    }
  }
  return null;
}

const FORBIDDEN = /\.(psd|aseprite|ase|tmx|tsx|zip|url|pdf|txt)$|__MACOSX|COUPON|Parts/i;

export function copyAssets(sourceRoot, targetRoot, report) {
  rmSync(targetRoot, { recursive: true, force: true });
  const copied = [];
  for (const entry of copyTable()) {
    if (entry.match) {
      const dir = join(sourceRoot, entry.match.dir);
      const name = existsSync(dir) ? readdirSync(dir).find(n => entry.match.regex.test(n)) : undefined;
      if (!name) {
        report.missing.push(`${entry.match.dir}/*hest.png`);
        continue;
      }
      if (name !== '\u0421hest.png') report.replaced.push(`${entry.match.dir}/\u0421hest.png → ${entry.match.dir}/${name}`);
      place(join(dir, name), join(targetRoot, entry.to));
      copied.push(entry.to);
      sources.set(sourceKey('templo', '\u0421hest.png'), entry.to);
      continue;
    }
    if (entry.folder) {
      const dir = join(sourceRoot, entry.folder);
      if (!existsSync(dir)) {
        report.missing.push(entry.folder);
        continue;
      }
      for (const name of readdirSync(dir)) {
        if (!name.toLowerCase().endsWith('.png') || FORBIDDEN.test(name) || !entry.keep(name)) continue;
        const to = `${entry.to}/${cleanName(name)}`;
        place(join(dir, name), join(targetRoot, to));
        copied.push(to);
      }
      continue;
    }
    let from = join(sourceRoot, entry.from);
    if (!existsSync(from)) {
      const found = findEquivalent(sourceRoot, entry.from);
      if (!found) {
        report.missing.push(entry.from);
        continue;
      }
      report.replaced.push(`${entry.from} → ${found.slice(sourceRoot.length + 1).replaceAll('\\', '/')}`);
      from = found;
    }
    if (entry.to.startsWith('tilesets/')) from = tiledVersion(sourceRoot, entry.from, from, report);
    place(from, join(targetRoot, entry.to));
    copied.push(entry.to);
    if (entry.to.startsWith('tilesets/')) sources.set(sourceKey(entry.from.split('/')[0], basename(from)), entry.to);
  }
  return copied;
}

// Origem (pacote + nome do PNG) → destino, para os .tmx acharem seus tilesets.
export const sources = new Map();
export const sourceKey = (pack, name) => `${pack}/${name.toLowerCase()}`;

// Os .tmx dos pacotes usam as cópias de Tiled_files; se o tamanho for outro, os índices dos tiles mudam.
function tiledVersion(sourceRoot, relative, current, report) {
  const pack = relative.split('/')[0];
  const dir = join(sourceRoot, pack, 'Tiled_files');
  if (!existsSync(dir)) return current;
  const name = readdirSync(dir).find(n => n.toLowerCase() === basename(current).toLowerCase());
  if (!name) return current;
  const tiled = join(dir, name);
  const a = pngSize(current), b = pngSize(tiled);
  if (a.width === b.width && a.height === b.height) return current;
  report.replaced.push(`${relative} (${a.width}×${a.height}) → ${pack}/Tiled_files/${name} (${b.width}×${b.height}), a versão usada pelos mapas do pacote`);
  return tiled;
}

function place(from, to) {
  if (FORBIDDEN.test(from) || !from.toLowerCase().endsWith('.png')) throw new Error(`Arquivo proibido: ${from}`);
  mkdirSync(dirname(to), { recursive: true });
  copyFileSync(from, to);
}
