// Regras do mapa top-down que não dependem do Phaser.
import { WorldDirection } from '../../../../../core/api/world.models';

export const TILE = 16;
// 6 tiles por segundo andando; correr multiplica.
export const WALK_SPEED = 96;
export const RUN_MULTIPLIER = 1.6;
// Distância (px) até um ponto de interação para aparecer o "E".
export const INTERACT_REACH = 20;
// Portas só de perto: o jogador encosta e aperta E.
export const DOOR_REACH = 14;
// Pausa da pose de repouso entre um ciclo e outro do idle.
export const IDLE_PAUSE_MS = 1800;

export interface Vector {
  x: number;
  y: number;
}

export interface Rect {
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface Keys {
  up: boolean;
  down: boolean;
  left: boolean;
  right: boolean;
}

// Velocidade normalizada; na diagonal a animação usa a direção horizontal.
export function velocityOf(keys: Keys, run: boolean): Vector {
  const x = (keys.right ? 1 : 0) - (keys.left ? 1 : 0);
  const y = (keys.down ? 1 : 0) - (keys.up ? 1 : 0);
  const length = Math.hypot(x, y);
  if (!length) return { x: 0, y: 0 };
  const speed = WALK_SPEED * (run ? RUN_MULTIPLIER : 1);
  return { x: (x / length) * speed, y: (y / length) * speed };
}

export function directionOf(velocity: Vector, previous: WorldDirection): WorldDirection {
  if (Math.abs(velocity.x) > 0.01) return velocity.x > 0 ? 'direita' : 'esquerda';
  if (Math.abs(velocity.y) > 0.01) return velocity.y > 0 ? 'baixo' : 'cima';
  return previous;
}

export function distanceToRect(point: Vector, rect: Rect): number {
  const dx = Math.max(rect.x - point.x, 0, point.x - (rect.x + rect.width));
  const dy = Math.max(rect.y - point.y, 0, point.y - (rect.y + rect.height));
  return Math.hypot(dx, dy);
}

export function inside(point: Vector, rect: Rect): boolean {
  return point.x >= rect.x && point.x < rect.x + rect.width && point.y >= rect.y && point.y < rect.y + rect.height;
}

// O alvo de interação mais próximo ao alcance, ou nulo.
export function nearest<T extends { area: Rect; reach?: number }>(point: Vector, targets: readonly T[], reach = INTERACT_REACH): T | null {
  let best: T | null = null;
  let bestDistance = Infinity;
  for (const target of targets) {
    const distance = distanceToRect(point, target.area);
    if (distance <= (target.reach ?? reach) && distance < bestDistance) {
      best = target;
      bestDistance = distance;
    }
  }
  return best;
}

// Propriedades de um objeto do Tiled como dicionário.
export function props(object: { properties?: { name: string; value: unknown }[] }): Record<string, string> {
  return Object.fromEntries((object.properties ?? []).map(p => [p.name, String(p.value)]));
}

// Pontos absolutos de uma polyline do Tiled.
export function routePoints(object: { x: number; y: number; polyline?: Vector[] }): Vector[] {
  return (object.polyline ?? []).map(p => ({ x: object.x + p.x, y: object.y + p.y }));
}

// Próximo alvo de quem anda por uma rota em laço: chegou perto do ponto atual, passa ao seguinte.
export function nextWaypoint(position: Vector, points: readonly Vector[], index: number, arrive = 2): number {
  if (!points.length) return 0;
  const target = points[index % points.length];
  return Math.hypot(target.x - position.x, target.y - position.y) <= arrive ? (index + 1) % points.length : index;
}

// Caminho da imagem de um tileset do .tmj (relativo a /game/maps/) → URL servida.
export function assetUrl(relative: string): string {
  return `/game/${relative.replace(/^(\.\.\/)+/, '')}`;
}

// Mapas que existem em public/game/maps. Um mapa salvo que saiu do jogo (o Templo) volta para o mundo.
export const MAPS = ['mundo', 'academia', 'biblioteca', 'casa', 'loja', 'taberna', 'veterinario'] as const;

export function knownMap(map: string | null | undefined): boolean {
  return !!map && (MAPS as readonly string[]).includes(map);
}

// Lugar com o artigo, para o aviso "E: entrar na Casa".
export const PLACES: Record<string, string> = {
  casa: 'na Casa',
  loja: 'no Shopping',
  biblioteca: 'na Biblioteca',
  academia: 'na Academia',
  veterinario: 'no Veterinário',
  taberna: 'na Taberna'
};

export function doorLabel(destino: string): string {
  return destino === 'mundo' ? 'sair' : `entrar ${PLACES[destino] ?? destino}`;
}

// Telas inteiras do Angular, abertas fora do mapa.
export const SCREENS: Record<string, string> = {
  eventos: '/guilda'
};

// Telas do Angular que ainda não existem: o mapa só avisa.
export const SOON: Record<string, string> = {};

export interface Bounds {
  x: number;
  y: number;
  width: number;
  height: number;
}

// Limites da câmera: num eixo em que o mapa é menor que a tela, os limites viram a própria tela centrada no mapa
// (a câmera fica parada no meio); no outro eixo, o mapa inteiro, e a câmera segue o jogador.
// Zoom máximo de um interior (telas muito grandes não viram só três tiles).
export const INTERIOR_MAX_ZOOM = 5;

// Zoom da câmera: o mapa externo usa o zoom padrão; um interior (casa, taberna, prédios) preenche a área toda
// (sem faixas vazias nem cômodo minúsculo), e a câmera segue o jogador no eixo que sobrar. Nunca abaixo de 1.
export function mapZoom(mapId: string, mapWidth: number, mapHeight: number, viewWidth: number, viewHeight: number, base: number): number {
  if (mapId === 'mundo' || mapWidth <= 0 || mapHeight <= 0 || viewWidth <= 0 || viewHeight <= 0) return base;
  const cover = Math.max(viewWidth / mapWidth, viewHeight / mapHeight);
  return Math.max(1, Math.min(INTERIOR_MAX_ZOOM, Math.floor(cover * 100) / 100));
}

export function cameraBounds(mapWidth: number, mapHeight: number, viewWidth: number, viewHeight: number, zoom: number): Bounds {
  const viewW = viewWidth / zoom;
  const viewH = viewHeight / zoom;
  const x = mapWidth < viewW ? (mapWidth - viewW) / 2 : 0;
  const y = mapHeight < viewH ? (mapHeight - viewH) / 2 : 0;
  return { x, y, width: Math.max(mapWidth, viewW), height: Math.max(mapHeight, viewH) };
}
