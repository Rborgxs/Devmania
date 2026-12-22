import { Injectable, signal } from '@angular/core';

export type HomeDialog = 'profile' | 'treasure';

// Pop-ups do topo (perfil e Tesouro): o topo abre, o layout mostra.
@Injectable({ providedIn: 'root' })
export class HomeDialogs {
  readonly open = signal<HomeDialog | null>(null);

  show(dialog: HomeDialog): void {
    this.open.set(dialog);
  }

  close(): void {
    this.open.set(null);
  }
}
