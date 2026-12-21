// Desenha um .tmj num PNG, para conferir o mapa sem abrir o jogo.
// Uso: node tools/game/preview.mjs <mapa.tmj> <saida.png> [escala]
import { readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { decodePng, encodePng } from './lib/png.mjs';

const FLIP_MASK = 0x1fffffff;

export function renderMap(mapPath, outPath, { scale = 1, grid = true, collision = true } = {}) {
  const map = JSON.parse(readFileSync(mapPath, 'utf8'));
  const base = dirname(mapPath);
  const T = map.tilewidth;
  const width = map.width * T, height = map.height * T;
  const out = { width: width * scale, height: height * scale, pixels: Buffer.alloc(width * scale * height * scale * 4) };
  const cache = new Map();
  const image = rel => {
    if (!cache.has(rel)) cache.set(rel, decodePng(resolve(base, rel)));
    return cache.get(rel);
  };

  const blend = (x, y, r, g, b, a) => {
    if (x < 0 || y < 0 || x >= width || y >= height || a === 0) return;
    for (let sy = 0; sy < scale; sy++) for (let sx = 0; sx < scale; sx++) {
      const o = ((y * scale + sy) * out.width + x * scale + sx) * 4;
      const k = a / 255;
      out.pixels[o] = out.pixels[o] * (1 - k) + r * k;
      out.pixels[o + 1] = out.pixels[o + 1] * (1 - k) + g * k;
      out.pixels[o + 2] = out.pixels[o + 2] * (1 - k) + b * k;
      out.pixels[o + 3] = 255;
    }
  };
  const draw = (img, sx, sy, sw, sh, dx, dy, flipX = false) => {
    for (let j = 0; j < sh; j++) for (let i = 0; i < sw; i++) {
      const si = flipX ? sx + sw - 1 - i : sx + i;
      const o = ((sy + j) * img.width + si) * 4;
      blend(dx + i, dy + j, img.pixels[o], img.pixels[o + 1], img.pixels[o + 2], img.pixels[o + 3]);
    }
  };
  const tilesetOf = gid => {
    let found = null;
    for (const ts of map.tilesets) if (ts.firstgid <= gid && (!found || ts.firstgid > found.firstgid)) found = ts;
    return found;
  };

  for (const layer of map.layers) {
    if (layer.type === 'tilelayer') {
      const isCollision = layer.name === 'Colisao';
      if (isCollision && !collision) continue;
      layer.data.forEach((raw, i) => {
        const gid = raw & FLIP_MASK;
        if (!gid) return;
        const x = (i % map.width) * T, y = Math.floor(i / map.width) * T;
        if (isCollision) {
          for (let j = 0; j < T; j++) for (let k = 0; k < T; k++) if ((j + k) % 4 === 0) blend(x + k, y + j, 255, 0, 0, 140);
          return;
        }
        const ts = tilesetOf(gid);
        const local = gid - ts.firstgid;
        draw(image(ts.image), (local % ts.columns) * T, Math.floor(local / ts.columns) * T, T, T, x, y, (raw & 0x80000000) !== 0);
      });
    } else if (layer.type === 'objectgroup') {
      const sorted = [...layer.objects].sort((a, b) => a.y - b.y);
      for (const o of sorted) {
        if (o.gid) {
          const ts = tilesetOf(o.gid);
          const tile = ts.tiles.find(t => t.id === o.gid - ts.firstgid);
          const img = image(tile.image);
          draw(img, 0, 0, img.width, img.height, Math.round(o.x), Math.round(o.y - img.height));
          continue;
        }
        const color = { porta: [0, 120, 255], interativo: [255, 200, 0], npc: [255, 0, 255], spawn: [0, 255, 0], rota: [255, 255, 255] }[o.type] ?? [255, 255, 255];
        if (o.point || o.polyline) {
          const pts = o.polyline ? o.polyline.map(p => [o.x + p.x, o.y + p.y]) : [[o.x, o.y]];
          for (const [px, py] of pts) for (let j = -2; j <= 2; j++) for (let k = -2; k <= 2; k++) blend(Math.round(px) + k, Math.round(py) + j, ...color, 255);
        } else {
          for (let i = 0; i < o.width; i++) { blend(o.x + i, o.y, ...color, 255); blend(o.x + i, o.y + o.height - 1, ...color, 255); }
          for (let j = 0; j < o.height; j++) { blend(o.x, o.y + j, ...color, 255); blend(o.x + o.width - 1, o.y + j, ...color, 255); }
        }
      }
    }
  }

  if (grid) {
    for (let y = 0; y < height; y++) for (let x = 0; x < width; x++) {
      if (x % (T * 5) === 0 || y % (T * 5) === 0) blend(x, y, 0, 0, 0, x % (T * 10) === 0 || y % (T * 10) === 0 ? 160 : 70);
    }
  }
  encodePng(outPath, out);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [mapPath, outPath, scale] = process.argv.slice(2);
  renderMap(mapPath, outPath, { scale: Number(scale ?? 1) });
  console.log(`prévia: ${outPath}`);
}
