import { Injectable, signal } from '@angular/core';

// Telas que não são principais (os prédios do mapa) escondem a HUD enquanto estão abertas.
@Injectable({ providedIn: 'root' })
export class LayoutService {
  readonly hudHidden = signal(false);

  hideHud(): void {
    this.hudHidden.set(true);
  }

  showHud(): void {
    this.hudHidden.set(false);
  }
}
