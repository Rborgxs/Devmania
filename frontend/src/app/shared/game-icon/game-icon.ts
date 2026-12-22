import { Component, computed, input } from '@angular/core';
import { GameIconName, gameIconUrl } from './game-icons';

// Ícone em pixel art dos pacotes do jogo (public/game/ui/icones), sem suavizar.
@Component({
  selector: 'app-game-icon',
  standalone: true,
  template: `<img [src]="src()" [width]="size()" [height]="size()" alt="" draggable="false" />`,
  styles: `
    :host { display: inline-grid; place-items: center; line-height: 0; }
    img { image-rendering: pixelated; }
  `,
  host: { 'aria-hidden': 'true' }
})
export class GameIcon {
  readonly name = input.required<GameIconName>();
  readonly size = input(24);

  readonly src = computed(() => gameIconUrl(this.name(), this.size() <= 16 ? 16 : 32));
}
