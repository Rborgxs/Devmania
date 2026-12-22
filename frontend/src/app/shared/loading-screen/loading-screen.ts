import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { randomTip } from './loading-tips';

// O galo (pet) andando para a direita: folha de 6×8 quadros de 32 px; o "walk" começa na linha 5 e
// a direção "direita" é a 4ª, então a linha 8 (6 quadros desenhados).
export const LOADING_SPRITE = '/game/pets/galo.png';

// Tela de loading do jogo: personagem andando, barra de madeira com preenchimento dourado e uma dica.
// Com `progress` nulo a barra fica indeterminada; com "Reduzir animações", tudo parado.
@Component({
  selector: 'app-loading-screen',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'status', 'aria-live': 'polite', '[class.loading--overlay]': 'overlay()' },
  template: `
    <div class="loading">
      <span class="loading__hero" aria-hidden="true" [style.background-image]="'url(' + sprite + ')'"></span>
      <p class="loading__label">{{ label() }}</p>
      <div class="loading__bar" role="progressbar" aria-label="Carregando" aria-valuemin="0" aria-valuemax="100"
        [attr.aria-valuenow]="percent()" [class.loading__bar--indeterminate]="percent() === null">
        <span class="loading__fill" [style.width.%]="percent() ?? 35"></span>
      </div>
      <p class="loading__tip">{{ tip }}</p>
    </div>
  `,
  styleUrl: './loading-screen.css'
})
export class LoadingScreen {
  // 0 a 1 (progresso real do loader) ou nulo (indeterminado).
  readonly progress = input<number | null>(null);
  readonly label = input('Carregando…');
  // Cobre a tela inteira (troca de rota) em vez de só o contêiner.
  readonly overlay = input(false);

  readonly sprite = LOADING_SPRITE;
  readonly tip = randomTip();
  readonly percent = computed(() => {
    const p = this.progress();
    return p === null ? null : Math.round(Math.max(0, Math.min(1, p)) * 100);
  });
}
