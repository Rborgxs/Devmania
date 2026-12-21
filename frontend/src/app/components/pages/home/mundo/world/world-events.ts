import { Injectable, signal } from '@angular/core';
import { Vector } from './world-logic';

// Mapa e posição em que o jogador estava, para reabrir o jogo no mesmo lugar.
@Injectable({ providedIn: 'root' })
export class WorldEvents {
  readonly map = signal('mundo');

  private readonly positions = new Map<string, Vector>();

  savePosition(map: string, position: Vector): void {
    this.map.set(map);
    this.positions.set(map, { x: position.x, y: position.y });
  }

  lastPosition(map: string): Vector | null {
    return this.positions.get(map) ?? null;
  }
}
