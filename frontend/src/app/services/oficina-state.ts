import { Injectable, signal } from '@angular/core';

export type OficinaTab = 'avatar' | 'loja' | 'inventario';

@Injectable({ providedIn: 'root' })
export class OficinaStateService {
  activeTab = signal<OficinaTab>('avatar');

  setActiveTab(tab: OficinaTab): void {
    this.activeTab.set(tab);
  }
}
