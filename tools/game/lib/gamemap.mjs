// Monta um mapa ortogonal 16×16 e exporta como .tmj (JSON do Tiled) com os tilesets embutidos.
import { join } from 'node:path';
import { pngSize } from './png.mjs';
import { resolveGid } from './tmx.mjs';
import { sourceKey, sources } from '../copy.mjs';

export const TILE = 16;
export const CATEGORIES = ['Chao', 'Caminhos', 'Decoracao', 'Acima'];
export const COLLISION_TILESET = 'tilesets/colisao.png';
const STILL = /portas-janelas|portas-bau/;

// Camadas dos .tmx dos pacotes → categoria do jogo. Personagens desenhados em tiles saem: viram sprites.
const LAYER_RULES = [
  [/cat|bird|character|cultist|cultst|leader|ghost|discoverer/i, null],
  [/roof|windows_top|stovepipe|walls_top|top_details|^trees|tree/i, 'Acima'],
  [/^road/i, 'Caminhos'],
  [/^(ground|floor|water|walls_under_water|plates|spots|site|house_platform|carpet|grass$|tile layer|floor2)/i, 'Chao'],
  [/./, 'Decoracao']
];

// Camadas que bloqueiam a passagem.
const SOLID = /wall|house$|house_wall|fence|furniture|^objects|boxes|forge|barrel|cart|supplies|tent$|statue|column|bricks|chest|spikes|blades|^water$|walls_under_water|stairs|sign/i;

export function classifyLayer(name) {
  for (const [rule, category] of LAYER_RULES) if (rule.test(name)) return category;
  return 'Decoracao';
}

export class GameMap {
  constructor(name, width, height, gameRoot) {
    this.name = name;
    this.width = width;
    this.height = height;
    this.gameRoot = gameRoot;
    this.tilesets = [];
    this.byKey = new Map();
    this.layers = new Map(CATEGORIES.map(c => [c, []]));
    this.collision = new Uint8Array(width * height);
    this.objects = [];
    this.images = [];
    this.dropped = new Set();
    this.nextObjectId = 1;
    this.tileset(COLLISION_TILESET);
  }

  tileset(key, extra = {}) {
    if (this.byKey.has(key)) {
      const found = this.tilesets[this.byKey.get(key)];
      Object.assign(found.tiles, extra.tiles ?? {});
      return this.byKey.get(key);
    }
    const { width, height } = pngSize(join(this.gameRoot, key));
    const columns = Math.floor(width / TILE);
    this.tilesets.push({
      key,
      name: key.replace(/^tilesets\//, '').replace(/\.png$/, ''),
      imagewidth: width,
      imageheight: height,
      columns,
      tilecount: columns * Math.floor(height / TILE),
      tiles: { ...(extra.tiles ?? {}) }
    });
    this.byKey.set(key, this.tilesets.length - 1);
    return this.tilesets.length - 1;
  }

  sublayer(category, index) {
    const list = this.layers.get(category);
    while (list.length <= index) list.push(new Array(this.width * this.height).fill(null));
    return list[index];
  }

  put(category, x, y, tilesetKey, local, { sub = 0, flags = 0, solid = false } = {}) {
    if (x < 0 || y < 0 || x >= this.width || y >= this.height) return;
    const ts = this.tileset(tilesetKey);
    this.sublayer(category, sub)[y * this.width + x] = { ts, local, flags };
    if (solid) this.block(x, y);
  }

  fill(category, x, y, w, h, tilesetKey, local, options) {
    for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.put(category, x + i, y + j, tilesetKey, local, options);
  }

  block(x, y, w = 1, h = 1) {
    for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
      const cx = x + i, cy = y + j;
      if (cx >= 0 && cy >= 0 && cx < this.width && cy < this.height) this.collision[cy * this.width + cx] = 1;
    }
  }

  unblock(x, y, w = 1, h = 1) {
    for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
      const cx = x + i, cy = y + j;
      if (cx >= 0 && cy >= 0 && cx < this.width && cy < this.height) this.collision[cy * this.width + cx] = 0;
    }
  }

  // Copia um retângulo de tiles de um tileset (em colunas e linhas da imagem) para (x, y).
  paste(category, tilesetKey, col, row, w, h, x, y, options = {}) {
    const ts = this.tilesets[this.tileset(tilesetKey)];
    for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
      this.put(category, x + i, y + j, tilesetKey, (row + j) * ts.columns + col + i, options);
    }
  }

  // Interiores: tudo sólido, menos as áreas andáveis; depois os móveis voltam a ser sólidos.
  walkable(areas, solids = []) {
    this.block(0, 0, this.width, this.height);
    for (const [x, y, w, h] of areas) this.unblock(x, y, w, h);
    for (const [x, y, w, h] of solids) this.block(x, y, w ?? 1, h ?? 1);
  }

  clearRect(x, y, w, h) {
    for (const list of this.layers.values()) for (const layer of list) {
      for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
        const cx = x + i, cy = y + j;
        if (cx >= 0 && cy >= 0 && cx < this.width && cy < this.height) layer[cy * this.width + cx] = null;
      }
    }
  }

  // Cola um recorte de um .tmx do pacote em (ox, oy). Devolve o recorte usado.
  stamp(tmx, pack, rect, ox, oy, { skip = () => false, solid = SOLID, categoryOf = classifyLayer, collide = true } = {}) {
    const counts = new Map();
    for (const layer of tmx.layers) {
      if (!layer.visible || skip(layer.name)) continue;
      const category = categoryOf(layer.name);
      if (!category) continue;
      const sub = counts.get(category) ?? 0;
      counts.set(category, sub + 1);
      const isSolid = collide && solid.test(layer.name);
      for (const [key, gid] of layer.cells) {
        const [sx, sy] = key.split(',').map(Number);
        if (sx < rect.x || sy < rect.y || sx >= rect.x + rect.width || sy >= rect.y + rect.height) continue;
        const resolved = resolveGid(tmx, gid);
        if (!resolved) continue;
        const target = sources.get(sourceKey(pack, resolved.tileset.image.split('/').pop()));
        if (!target) {
          this.dropped.add(`${pack}/${resolved.tileset.image}`);
          continue;
        }
        // Portas e janelas ficam paradas (fechadas): só fumaça, fogo, luz e árvores animam.
        const animation = STILL.test(target) ? {} : Object.fromEntries(Object.entries(resolved.tileset.tiles));
        this.tileset(target, { tiles: animation });
        this.put(category, ox + sx - rect.x, oy + sy - rect.y, target, resolved.local, { sub, flags: resolved.flags, solid: isSolid });
      }
    }
  }

  object(fields) {
    const object = { id: this.nextObjectId++, name: '', type: '', x: 0, y: 0, width: 0, height: 0, rotation: 0, visible: true, ...fields };
    if (fields.properties) {
      object.properties = Object.entries(fields.properties).map(([name, value]) => ({
        name,
        type: typeof value === 'boolean' ? 'bool' : typeof value === 'number' ? 'int' : 'string',
        value
      }));
    }
    this.objects.push(object);
    return object;
  }

  // Ponto em tiles (centro do tile por padrão).
  spawn(name, tx, ty) {
    return this.object({ name, type: 'spawn', x: tx * TILE + TILE / 2, y: ty * TILE + TILE / 2, point: true });
  }

  door(destino, spawn, tx, ty, w = 1, h = 1) {
    return this.object({ name: `porta-${destino}`, type: 'porta', x: tx * TILE, y: ty * TILE, width: w * TILE, height: h * TILE, properties: { destino, spawn } });
  }

  // Nome escrito sobre uma construção (o jogo desenha o texto).
  label(text, tx, ty) {
    return this.object({ name: text, type: 'rotulo', x: tx * TILE, y: ty * TILE, point: true });
  }

  interactive(abre, tx, ty, w = 1, h = 1, label = abre) {
    return this.object({ name: label, type: 'interativo', x: tx * TILE, y: ty * TILE, width: w * TILE, height: h * TILE, properties: { abre } });
  }

  npc(id, tx, ty, { rota, abre, anim } = {}) {
    const properties = { id };
    if (rota) properties.rota = rota;
    if (abre) properties.abre = abre;
    if (anim) properties.anim = anim;
    return this.object({ name: id, type: 'npc', x: tx * TILE + TILE / 2, y: ty * TILE + TILE, point: true, properties });
  }

  route(name, points) {
    const [first, ...rest] = points;
    return this.object({
      name,
      type: 'rota',
      x: first[0] * TILE + TILE / 2,
      y: first[1] * TILE + TILE,
      polyline: [{ x: 0, y: 0 }, ...rest.map(([x, y]) => ({ x: (x - first[0]) * TILE, y: (y - first[1]) * TILE }))]
    });
  }

  // Objeto solto da coleção de imagens, com a base em (tx, ty) no centro do tile. base = altura da colisão em px.
  image(path, tx, ty, { base = 0, offsetX = 0 } = {}) {
    let index = this.images.findIndex(i => i.path === path);
    if (index < 0) {
      const { width, height } = pngSize(join(this.gameRoot, path));
      this.images.push({ path, width, height, base });
      index = this.images.length - 1;
    }
    const { width, height } = this.images[index];
    this.objects.push({
      id: this.nextObjectId++,
      name: path.split('/').pop().replace('.png', ''),
      type: '',
      gid: { collection: index },
      x: tx * TILE + TILE / 2 - width / 2 + offsetX,
      y: ty * TILE + TILE,
      width,
      height,
      rotation: 0,
      visible: true
    });
  }

  toJSON() {
    let next = 1;
    const tilesets = [];
    const firstgids = [];
    for (const ts of this.tilesets) {
      firstgids.push(next);
      tilesets.push({
        firstgid: next,
        name: ts.name,
        image: `../${ts.key}`,
        imagewidth: ts.imagewidth,
        imageheight: ts.imageheight,
        tilewidth: TILE,
        tileheight: TILE,
        tilecount: ts.tilecount,
        columns: ts.columns,
        margin: 0,
        spacing: 0,
        tiles: [
          ...Object.entries(ts.tiles).map(([id, t]) => ({ id: +id, ...t })),
          ...(ts.key === COLLISION_TILESET ? [{ id: 0, properties: [{ name: 'collides', type: 'bool', value: true }] }] : [])
        ]
      });
      next += ts.tilecount;
    }

    const gidOf = cell => (cell ? firstgids[cell.ts] + cell.local + cell.flags : 0);
    const layers = [];
    let layerId = 1;
    const tileLayer = (name, data, extra = {}) =>
      layers.push({ id: layerId++, name, type: 'tilelayer', x: 0, y: 0, width: this.width, height: this.height, opacity: 1, visible: true, data, ...extra });

    for (const category of ['Chao', 'Caminhos', 'Decoracao']) {
      this.layers.get(category).forEach((layer, i) => tileLayer(i ? `${category} ${i + 1}` : category, layer.map(gidOf)));
    }

    const collisionTs = this.byKey.get(COLLISION_TILESET);
    const collisionGid = firstgids[collisionTs];
    tileLayer('Colisao', Array.from(this.collision, v => (v ? collisionGid : 0)), { visible: false });

    this.layers.get('Acima').forEach((layer, i) => tileLayer(i ? `Acima ${i + 1}` : 'Acima', layer.map(gidOf)));

    let collectionFirstGid = null;
    if (this.images.length) {
      collectionFirstGid = next;
      tilesets.push({
        firstgid: next,
        name: 'objetos-soltos',
        tilecount: this.images.length,
        columns: 0,
        tilewidth: Math.max(...this.images.map(i => i.width)),
        tileheight: Math.max(...this.images.map(i => i.height)),
        margin: 0,
        spacing: 0,
        grid: { orientation: 'orthogonal', width: 1, height: 1 },
        tiles: this.images.map((img, id) => ({
          id,
          image: `../${img.path}`,
          imagewidth: img.width,
          imageheight: img.height,
          ...(img.base ? { properties: [{ name: 'base', type: 'int', value: img.base }] } : {})
        }))
      });
    }

    const objects = this.objects.map(o => (o.gid?.collection !== undefined ? { ...o, gid: collectionFirstGid + o.gid.collection } : o));
    layers.push({ id: layerId++, name: 'Objetos', type: 'objectgroup', draworder: 'topdown', x: 0, y: 0, opacity: 1, visible: true, objects });

    return {
      compressionlevel: -1,
      type: 'map',
      version: '1.10',
      tiledversion: '1.10.2',
      orientation: 'orthogonal',
      renderorder: 'right-down',
      infinite: false,
      width: this.width,
      height: this.height,
      tilewidth: TILE,
      tileheight: TILE,
      nextlayerid: layerId,
      nextobjectid: this.nextObjectId,
      layers,
      tilesets
    };
  }
}
