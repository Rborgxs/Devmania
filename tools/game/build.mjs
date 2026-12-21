// Gera frontend/public/game a partir de assets/craftpix: copia os PNGs, monta os mapas e o manifest.
// Uso, na raiz do repositório:  node tools/game/build.mjs [--preview <pasta>]
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { copyAssets } from './copy.mjs';
import { COLLISION_TILESET } from './lib/gamemap.mjs';
import { encodePng } from './lib/png.mjs';
import { buildManifest } from './manifest.mjs';
import { renderMap } from './preview.mjs';
import { validateMap } from './validate.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const sourceRoot = join(root, 'assets/craftpix');
const gameRoot = join(root, 'frontend/public/game');

const MAPS = ['mundo', 'casa', 'loja', 'biblioteca', 'academia', 'veterinario', 'taberna', 'templo'];

if (!existsSync(sourceRoot)) {
  console.error(`Não achei ${sourceRoot}. Extraia os pacotes da CraftPix em assets/craftpix/<pacote>/.`);
  process.exit(1);
}

const report = { missing: [], replaced: [] };
const copied = copyAssets(sourceRoot, gameRoot, report);

// Tile invisível da camada Colisao (vermelho translúcido, para enxergar no Tiled).
const pixels = Buffer.alloc(16 * 16 * 4);
for (let i = 0; i < 256; i++) pixels.set([220, 40, 40, 110], i * 4);
mkdirSync(dirname(join(gameRoot, COLLISION_TILESET)), { recursive: true });
encodePng(join(gameRoot, COLLISION_TILESET), { width: 16, height: 16, pixels });

const dropped = new Set();
mkdirSync(join(gameRoot, 'maps'), { recursive: true });
for (const id of MAPS) {
  const { build } = await import(`./maps/${id}.mjs`);
  const map = build(sourceRoot, gameRoot);
  map.dropped.forEach(d => dropped.add(d));
  writeFileSync(join(gameRoot, 'maps', `${id}.tmj`), JSON.stringify(map.toJSON()));
}

const errors = [];
for (const id of MAPS) errors.push(...validateMap(join(gameRoot, 'maps', `${id}.tmj`)));
writeFileSync(join(gameRoot, 'manifest.json'), `${JSON.stringify(buildManifest(gameRoot, MAPS, errors), null, 2)}\n`);

console.log(`${copied.length} PNGs copiados para frontend/public/game.`);
report.replaced.forEach(r => console.log(`  origem trocada: ${r}`));
report.missing.forEach(m => console.log(`  NÃO ENCONTRADO: ${m}`));
if (dropped.size) console.log(`  camadas sem tileset copiado (ficaram de fora): ${[...dropped].sort().join(', ')}`);
console.log(`${MAPS.length} mapas gerados em frontend/public/game/maps.`);

const previewIndex = process.argv.indexOf('--preview');
if (previewIndex > 0) {
  const out = process.argv[previewIndex + 1];
  mkdirSync(out, { recursive: true });
  for (const id of MAPS) renderMap(join(gameRoot, 'maps', `${id}.tmj`), join(out, `${id}.png`));
  console.log(`Prévias em ${out}.`);
}

if (errors.length || report.missing.length) {
  errors.forEach(e => console.error(`ERRO: ${e}`));
  process.exit(1);
}
