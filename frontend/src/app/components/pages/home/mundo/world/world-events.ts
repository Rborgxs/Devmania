import { Injectable, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { Vector } from './world-logic';

export type WorldSceneName = 'World' | 'Tavern';

@Injectable({ providedIn: 'root' })
export class WorldEvents {
  readonly doors = new Subject<string>();

  readonly scene = signal<WorldSceneName>('World');

  private readonly positions = new Map<WorldSceneName, Vector>();

  door(destino: string): void {
    this.doors.next(destino);
  }

  savePosition(scene: WorldSceneName, position: Vector): void {
    this.positions.set(scene, { x: position.x, y: position.y });
  }

  lastPosition(scene: WorldSceneName): Vector | null {
    return this.positions.get(scene) ?? null;
  }

  forget(scene: WorldSceneName): void {
    this.positions.delete(scene);
  }
}
