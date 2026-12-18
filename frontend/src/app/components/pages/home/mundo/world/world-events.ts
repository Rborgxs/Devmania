import { Injectable, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { Vector } from './world-logic';

export type WorldSceneName = 'World' | 'Tavern';

/**
 * Ponte entre o Phaser e o Angular (seção 13.1). O jogo avisa quando o jogador passa por uma porta;
 * a tela do mundo decide para onde ir. Guarda também a cena e a posição de cada mapa, para o jogador
 * voltar de onde saiu depois de visitar a Academia ou a Oficina.
 */
@Injectable({ providedIn: 'root' })
export class WorldEvents {
  /** Destino da porta (propriedade "destino" no Tiled). */
  readonly doors = new Subject<string>();

  /** Cena em que o jogador estava (para reabrir o mapa no mesmo lugar). */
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
