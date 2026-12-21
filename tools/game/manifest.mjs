// Gera o manifest.json conferindo cada folha pelo tamanho real da imagem.
import { join } from 'node:path';
import { decodePng, pngSize } from './lib/png.mjs';
import { EXPECTED_SKIN_FRAMES, INIMIGOS, NPCS, OBJECTS, PETS, SKINS } from './sheets.mjs';

const FPS = { idle: 4, walk: 10, run: 14 };

// Pixel opaco num quadro (alfa acima do limite).
const opaque = (img, x, y) => img.pixels[(y * img.width + x) * 4 + 3] > 40;

function frameBox(img, fw, fh, index) {
  const columns = Math.floor(img.width / fw);
  const ox = (index % columns) * fw, oy = Math.floor(index / columns) * fh;
  let x0 = fw, y0 = fh, x1 = -1, y1 = -1;
  for (let y = 0; y < fh; y++) for (let x = 0; x < fw; x++) {
    if (!opaque(img, ox + x, oy + y)) continue;
    x0 = Math.min(x0, x); y0 = Math.min(y0, y); x1 = Math.max(x1, x); y1 = Math.max(y1, y);
  }
  return x1 < 0 ? null : { x: x0, y: y0, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}

function sheet(gameRoot, entry, errors) {
  const [fw, fh] = Array.isArray(entry.frame) ? entry.frame : [entry.frame, entry.frame];
  const anims = {};
  let bounds = null;
  for (const [name, anim] of Object.entries(entry.anims)) {
    const img = decodePng(join(gameRoot, anim.file));
    const { width, height } = img;
    const columns = Math.floor(width / fw);
    const sheetRows = Math.floor(height / fh);
    if (width % fw || height % fh) errors.push(`${anim.file}: ${width}×${height} não divide em quadros de ${fw}×${fh}`);
    let framesByRow;
    if (anim.rows) {
      if (anim.frames > columns || (anim.rowOffset ?? 0) + anim.rows.length > sheetRows) errors.push(`${anim.file}: ${anim.frames} quadros × ${anim.rows.length} linhas não cabem`);
      // Algumas linhas têm menos quadros desenhados (ex.: o idle de costas): conta os não vazios.
      framesByRow = anim.rows.map((_, r) => {
        const row = (anim.rowOffset ?? 0) + r;
        let count = 0;
        while (count < anim.frames && frameBox(img, fw, fh, row * columns + count)) count++;
        return Math.max(count, 1);
      });
    } else if ((anim.start ?? 0) + anim.frames > columns * sheetRows) {
      errors.push(`${anim.file}: quadros ${anim.start ?? 0}+${anim.frames} passam de ${columns * sheetRows}`);
    }
    // Recorte das prévias: a união dos quadros de idle de frente.
    if (!bounds) {
      const first = anim.rows ? (anim.rowOffset ?? 0) * columns : anim.start ?? 0;
      const count = anim.rows ? framesByRow[0] : anim.frames;
      for (let i = 0; i < count; i++) {
        const box = frameBox(img, fw, fh, first + i);
        if (!box) continue;
        bounds = bounds
          ? { x: Math.min(bounds.x, box.x), y: Math.min(bounds.y, box.y), w: Math.max(bounds.x + bounds.w, box.x + box.w) - Math.min(bounds.x, box.x), h: Math.max(bounds.y + bounds.h, box.y + box.h) - Math.min(bounds.y, box.y) }
          : box;
      }
    }
    anims[name] = {
      file: `/game/${anim.file}`,
      frames: anim.frames,
      columns,
      sheetRows,
      fps: anim.fps ?? FPS[name] ?? 8,
      ...(anim.rows ? { rows: anim.rows, rowOffset: anim.rowOffset ?? 0, framesByRow } : { start: anim.start ?? 0 })
    };
  }
  const feet = bounds ? Math.round(((bounds.y + bounds.h) / fh) * 1000) / 1000 : 1;
  return { id: entry.id, frameWidth: fw, frameHeight: fh, feet, bounds: bounds ?? { x: 0, y: 0, w: fw, h: fh }, ...(entry.scale ? { scale: entry.scale } : {}), anims };
}

export function buildManifest(gameRoot, maps, errors) {
  for (const skin of SKINS) {
    const expected = EXPECTED_SKIN_FRAMES[skin.id.split('-')[0]];
    for (const [anim, count] of Object.entries(expected)) {
      const { width } = pngSize(join(gameRoot, skin.anims[anim].file));
      if (width / 64 !== count) errors.push(`${skin.id} ${anim}: a folha tem ${width / 64} quadros, esperado ${count}`);
    }
  }
  return {
    version: 2,
    tileSize: 16,
    skins: SKINS.map(s => sheet(gameRoot, s, errors)),
    npcs: NPCS.map(s => sheet(gameRoot, s, errors)),
    inimigos: INIMIGOS.map(s => sheet(gameRoot, s, errors)),
    pets: PETS.map(s => sheet(gameRoot, s, errors)),
    objects: OBJECTS.map(s => sheet(gameRoot, s, errors)),
    maps: maps.map(id => ({ id, file: `/game/maps/${id}.tmj` }))
  };
}
