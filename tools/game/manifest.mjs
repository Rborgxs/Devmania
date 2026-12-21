// Gera o manifest.json conferindo cada folha pelo tamanho real da imagem.
import { join } from 'node:path';
import { pngSize } from './lib/png.mjs';
import { EXPECTED_SKIN_FRAMES, INIMIGOS, NPCS, OBJECTS, PETS, SKINS } from './sheets.mjs';

const FPS = { idle: 6, walk: 10, run: 14 };

function sheet(gameRoot, entry, errors) {
  const [fw, fh] = Array.isArray(entry.frame) ? entry.frame : [entry.frame, entry.frame];
  const anims = {};
  for (const [name, anim] of Object.entries(entry.anims)) {
    const { width, height } = pngSize(join(gameRoot, anim.file));
    const columns = Math.floor(width / fw);
    const sheetRows = Math.floor(height / fh);
    if (width % fw || height % fh) errors.push(`${anim.file}: ${width}×${height} não divide em quadros de ${fw}×${fh}`);
    if (anim.rows) {
      if (anim.frames > columns || (anim.rowOffset ?? 0) + anim.rows.length > sheetRows) errors.push(`${anim.file}: ${anim.frames} quadros × ${anim.rows.length} linhas não cabem`);
    } else if ((anim.start ?? 0) + anim.frames > columns * sheetRows) {
      errors.push(`${anim.file}: quadros ${anim.start ?? 0}+${anim.frames} passam de ${columns * sheetRows}`);
    }
    anims[name] = {
      file: `/game/${anim.file}`,
      frames: anim.frames,
      columns,
      fps: anim.fps ?? FPS[name] ?? 8,
      ...(anim.rows ? { rows: anim.rows, rowOffset: anim.rowOffset ?? 0 } : { start: anim.start ?? 0 })
    };
  }
  return { id: entry.id, frameWidth: fw, frameHeight: fh, ...(entry.scale ? { scale: entry.scale } : {}), anims };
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
