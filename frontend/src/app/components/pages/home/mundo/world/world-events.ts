import { Injectable, PLATFORM_ID, computed, effect, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AuthService } from '../../../../../services/auth';
import { Vector, knownMap } from './world-logic';

export const WORLD_SESSION_PREFIX = 'devmania:mundo:';

interface WorldSession {
  map: string;
  positions: Record<string, Vector>;
}

// Mapa e posição em que o jogador estava, para reabrir o jogo no mesmo lugar (também depois do F5, na mesma aba).
@Injectable({ providedIn: 'root' })
export class WorldEvents {
  private readonly auth = inject(AuthService);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly key = computed(() => {
    const id = this.auth.player()?.userId;
    return id ? `${WORLD_SESSION_PREFIX}${id}` : null;
  });

  readonly map = signal('mundo');

  private positions = new Map<string, Vector>();
  private loadedFor: string | null = null;

  constructor() {
    // O usuário chega depois do reload: relê a sessão dele; trocou o mapa: grava.
    effect(() => this.load(this.key()));
    effect(() => {
      this.map();
      this.write();
    });
  }

  savePosition(map: string, position: Vector): void {
    const last = this.positions.get(map);
    this.map.set(map);
    if (last && Math.abs(last.x - position.x) < 1 && Math.abs(last.y - position.y) < 1) return;
    this.positions.set(map, { x: position.x, y: position.y });
    this.write();
  }

  lastPosition(map: string): Vector | null {
    return this.positions.get(map) ?? null;
  }

  // Lê já (o Mundo chama antes de montar o jogo, sem esperar o effect).
  restore(): void {
    this.load(this.key());
  }

  private load(key: string | null): void {
    if (!this.browser || !key || key === this.loadedFor) return;
    this.loadedFor = key;
    try {
      const raw = sessionStorage.getItem(key);
      const saved = raw ? (JSON.parse(raw) as Partial<WorldSession>) : null;
      if (!saved || typeof saved.map !== 'string') return;
      // Só mapas que ainda existem: um mapa removido (o Templo) faria o jogo abrir preto.
      this.positions = new Map(
        Object.entries(saved.positions ?? {}).filter(([map, v]) => knownMap(map) && v && Number.isFinite(v.x) && Number.isFinite(v.y))
      );
      this.map.set(knownMap(saved.map) ? saved.map : 'mundo');
    } catch {
      // Sessão corrompida: começa no mundo.
    }
  }

  private write(): void {
    const key = this.key();
    if (!this.browser || !key || key !== this.loadedFor) return;
    try {
      const session: WorldSession = { map: this.map(), positions: Object.fromEntries(this.positions) };
      sessionStorage.setItem(key, JSON.stringify(session));
    } catch {
      // Sem espaço ou modo privado: vale só nesta visita.
    }
  }
}
