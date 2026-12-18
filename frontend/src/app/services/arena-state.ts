import { Injectable, signal } from '@angular/core';

export type BattleMode = 'feat' | 'fix' | 'style';

@Injectable({ providedIn: 'root' })
export class ArenaStateService {
  selectedMode = signal<BattleMode>('feat');

  setMode(mode: BattleMode): void {
    this.selectedMode.set(mode);
  }
}
