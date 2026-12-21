// Leitor de .tmx do Tiled (ortogonal, CSV, mapas infinitos em chunks, tilesets embutidos).
import { readFileSync } from 'node:fs';

const FLIP_MASK = 0x1fffffff;

const attrs = text => Object.fromEntries([...text.matchAll(/([\w:-]+)="([^"]*)"/g)].map(m => [m[1], m[2]]));

function parseTileset(block) {
  const head = attrs(block.match(/<tileset([^>]*)>/)[1]);
  const image = attrs(block.match(/<image([^>]*)\/>/)?.[1] ?? '');
  const tiles = {};
  for (const tile of block.matchAll(/<tile id="(\d+)"[^>]*>([\s\S]*?)<\/tile>/g)) {
    const frames = [...tile[2].matchAll(/<frame tileid="(\d+)" duration="(\d+)"\/>/g)].map(f => ({ tileid: +f[1], duration: +f[2] }));
    if (frames.length) tiles[tile[1]] = { animation: frames };
  }
  return {
    firstgid: +head.firstgid,
    name: head.name,
    tilewidth: +head.tilewidth,
    tileheight: +head.tileheight,
    tilecount: +head.tilecount,
    columns: +head.columns,
    image: image.source,
    imagewidth: +image.width,
    imageheight: +image.height,
    tiles
  };
}

function parseCells(body, cells) {
  const add = (x0, y0, width, csv) => {
    csv.split(',').forEach((value, i) => {
      const gid = Number(value.trim());
      if (gid) cells.set(`${x0 + (i % width)},${y0 + Math.floor(i / width)}`, gid);
    });
  };
  const chunks = [...body.matchAll(/<chunk([^>]*)>([\s\S]*?)<\/chunk>/g)];
  if (chunks.length) {
    for (const chunk of chunks) {
      const a = attrs(chunk[1]);
      add(+a.x, +a.y, +a.width, chunk[2]);
    }
  } else {
    const data = body.match(/<data[^>]*>([\s\S]*?)<\/data>/);
    if (data) add(0, 0, +attrs(body.match(/^[^>]*/)[0]).width || 0, data[1]);
  }
}

export function parseTmx(path) {
  const xml = readFileSync(path, 'utf8');
  const map = attrs(xml.match(/<map([^>]*)>/)[1]);
  if (map.orientation !== 'orthogonal') throw new Error(`${path}: só mapas ortogonais`);
  const tilesets = [...xml.matchAll(/<tileset[\s\S]*?<\/tileset>/g)].map(m => parseTileset(m[0]));
  const layers = [];
  for (const layer of xml.matchAll(/<layer([^>]*)>([\s\S]*?)<\/layer>/g)) {
    const a = attrs(layer[1]);
    const cells = new Map();
    parseCells(`${layer[1]}>${layer[2]}`, cells);
    layers.push({ name: a.name, visible: a.visible !== '0', cells });
  }
  return { tilewidth: +map.tilewidth, tileheight: +map.tileheight, tilesets, layers };
}

// Tileset e índice local de um gid (sem os bits de espelhamento).
export function resolveGid(tmx, gid) {
  const id = gid & FLIP_MASK;
  let found = null;
  for (const tileset of tmx.tilesets) if (tileset.firstgid <= id && (!found || tileset.firstgid > found.firstgid)) found = tileset;
  return found ? { tileset: found, local: id - found.firstgid, flags: gid - id } : null;
}

// Retângulo usado pelas camadas (para recortar o mapa infinito).
export function bounds(tmx, layerFilter = () => true) {
  let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
  for (const layer of tmx.layers) {
    if (!layerFilter(layer)) continue;
    for (const key of layer.cells.keys()) {
      const [x, y] = key.split(',').map(Number);
      minX = Math.min(minX, x); minY = Math.min(minY, y);
      maxX = Math.max(maxX, x); maxY = Math.max(maxY, y);
    }
  }
  return { x: minX, y: minY, width: maxX - minX + 1, height: maxY - minY + 1 };
}
