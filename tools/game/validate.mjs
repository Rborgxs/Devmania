// Confere cada mapa gerado: do spawn de chegada, andando pelos tiles livres, dá para alcançar
// toda porta, todo ponto de interação e todo NPC que abre uma tela. Mesmos alcances do jogo.
import { readFileSync } from 'node:fs';

const TILE = 16;
const DOOR_REACH = 14;
const INTERACT_REACH = 20;

const props = o => Object.fromEntries((o.properties ?? []).map(p => [p.name, p.value]));

function distanceToRect(px, py, r) {
  const dx = Math.max(r.x - px, 0, px - (r.x + r.width));
  const dy = Math.max(r.y - py, 0, py - (r.y + r.height));
  return Math.hypot(dx, dy);
}

export function validateMap(path) {
  const map = JSON.parse(readFileSync(path, 'utf8'));
  const id = path.replaceAll('\\', '/').split('/').pop().replace('.tmj', '');
  const errors = [];
  const { width: w, height: h } = map;
  const solid = new Uint8Array(w * h);
  map.layers.find(l => l.name === 'Colisao')?.data.forEach((gid, i) => gid && (solid[i] = 1));
  const objects = map.layers.find(l => l.type === 'objectgroup')?.objects ?? [];
  const props0 = objects.map(o => ({ ...o, p: props(o) }));
  // NPC parado tem corpo nos pés.
  for (const o of props0) {
    if (o.type === 'npc' && !o.p.rota) solid[Math.floor((o.y - 1) / TILE) * w + Math.floor(o.x / TILE)] = 1;
  }

  const startName = id === 'mundo' ? 'spawn' : 'entrada';
  const start = props0.find(o => o.type === 'spawn' && o.name === startName);
  if (!start) return [`${id}: falta o spawn "${startName}"`];

  const seen = new Uint8Array(w * h);
  const queue = [[Math.floor(start.x / TILE), Math.floor(start.y / TILE)]];
  if (solid[queue[0][1] * w + queue[0][0]]) errors.push(`${id}: o spawn "${startName}" está num tile sólido`);
  seen[queue[0][1] * w + queue[0][0]] = 1;
  while (queue.length) {
    const [x, y] = queue.pop();
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const nx = x + dx, ny = y + dy;
      if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[ny * w + nx] || solid[ny * w + nx]) continue;
      seen[ny * w + nx] = 1;
      queue.push([nx, ny]);
    }
  }

  const reachable = (rect, reach) => {
    for (let ty = 0; ty < h; ty++) for (let tx = 0; tx < w; tx++) {
      if (seen[ty * w + tx] && distanceToRect(tx * TILE + 8, ty * TILE + 12, rect) <= reach) return true;
    }
    return false;
  };

  for (const o of props0) {
    if (o.type === 'porta' && !reachable(o, DOOR_REACH)) errors.push(`${id}: porta para ${o.p.destino} fora de alcance`);
    if (o.type === 'interativo' && !reachable(o, INTERACT_REACH)) errors.push(`${id}: ponto "${o.name}" (${o.p.abre}) fora de alcance`);
    if (o.type === 'npc' && o.p.abre && !reachable({ x: o.x - 8, y: o.y - 16, width: 16, height: 16 }, INTERACT_REACH)) {
      errors.push(`${id}: NPC ${o.p.id} (${o.p.abre}) fora de alcance`);
    }
    if (o.type === 'spawn') {
      const tx = Math.floor(o.x / TILE), ty = Math.floor(o.y / TILE);
      if (!seen[ty * w + tx]) errors.push(`${id}: spawn "${o.name}" fora da área andável`);
      if (props0.some(d => d.type === 'porta' && o.x >= d.x && o.x < d.x + d.width && o.y >= d.y && o.y < d.y + d.height)) {
        errors.push(`${id}: spawn "${o.name}" dentro de uma porta`);
      }
    }
  }
  return errors;
}
