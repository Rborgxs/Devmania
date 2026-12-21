import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

// Formato de frontend/public/game/manifest.json (gerado por tools/game/build.mjs).
export type SheetDirection = 'baixo' | 'esquerda' | 'direita' | 'cima';

export interface SheetAnim {
  file: string;
  frames: number;
  columns: number;
  sheetRows: number;
  fps: number;
  rows?: SheetDirection[];
  rowOffset?: number;
  // Quadros desenhados em cada linha (algumas direções têm menos que frames).
  framesByRow?: number[];
  start?: number;
}

export interface Sheet {
  id: string;
  frameWidth: number;
  frameHeight: number;
  // Fração da altura do quadro onde ficam os pés: a origem do sprite no mapa.
  feet: number;
  // Área opaca do personagem no quadro (as prévias mostram só ela).
  bounds: { x: number; y: number; w: number; h: number };
  scale?: number;
  anims: Record<string, SheetAnim>;
}

export interface GameManifest {
  version: number;
  tileSize: number;
  skins: Sheet[];
  npcs: Sheet[];
  inimigos: Sheet[];
  pets: Sheet[];
  objects: Sheet[];
  maps: { id: string; file: string }[];
}

export const MANIFEST_URL = '/game/manifest.json';

// Índice de cada quadro de uma animação na folha (para uma direção, nas folhas direcionais).
export function animFrames(anim: SheetAnim, direction: SheetDirection = 'baixo'): number[] {
  if (anim.rows) {
    const index = Math.max(0, anim.rows.indexOf(direction));
    const row = (anim.rowOffset ?? 0) + index;
    const count = anim.framesByRow?.[index] ?? anim.frames;
    return Array.from({ length: count }, (_, i) => row * anim.columns + i);
  }
  return Array.from({ length: anim.frames }, (_, i) => (anim.start ?? 0) + i);
}

export function findSheet(manifest: GameManifest, id: string): Sheet | undefined {
  return [...manifest.skins, ...manifest.npcs, ...manifest.inimigos, ...manifest.pets, ...manifest.objects].find(s => s.id === id);
}

@Injectable({ providedIn: 'root' })
export class GameManifestService {
  private readonly http = inject(HttpClient);
  private loading: Promise<GameManifest> | null = null;

  readonly manifest = signal<GameManifest | null>(null);

  load(): Promise<GameManifest> {
    this.loading ??= firstValueFrom(this.http.get<GameManifest>(MANIFEST_URL)).then(manifest => {
      this.manifest.set(manifest);
      return manifest;
    });
    this.loading.catch(() => (this.loading = null));
    return this.loading;
  }

  sheet(id: string | null | undefined): Sheet | undefined {
    const manifest = this.manifest();
    return manifest && id ? findSheet(manifest, id) : undefined;
  }
}
