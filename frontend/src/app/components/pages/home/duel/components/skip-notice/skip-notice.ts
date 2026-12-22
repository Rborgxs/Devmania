import { Component, computed, effect, inject } from '@angular/core';
import { DuelSession } from '../../../../../../services/duel-session';
import { GameIcon } from '../../../../../../shared/game-icon/game-icon';
import { SfxDirective } from '../../../../../../shared/sfx/sfx.directive';
import { injectMotion } from '../../../../../../shared/motion/motion';

// Pedido de pular do adversário: faixa discreta no topo do editor, sem bloquear o código. Expira em 15 s.
@Component({
  selector: 'app-skip-notice',
  standalone: true,
  imports: [GameIcon, SfxDirective],
  template: `
    @if (session.mustAnswerSkip() && !session.finished()) {
      <div class="skip" role="status" aria-live="polite">
        <app-game-icon name="hourglass" [size]="24" />
        <span class="skip__text"><strong>{{ session.opponent()?.displayName }}</strong> pediu para pular</span>
        <span class="skip__time" [attr.aria-label]="'Responda em ' + seconds() + ' segundos'">{{ seconds() }}s</span>
        <button appSfx type="button" class="skip__btn skip__btn--yes" (click)="answer(true)">Aceitar</button>
        <button appSfx type="button" class="skip__btn" (click)="answer(false)">Recusar</button>
      </div>
    }
  `,
  styles: `
    :host { display: block; pointer-events: none; }
    .skip {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 4px 6px 4px 10px;
      pointer-events: auto;
      font-family: var(--font-ui);
      font-size: 1rem;
      color: var(--px-text);
      background: var(--px-wood);
      border: 3px solid var(--px-gold);
      box-shadow: 0 4px 0 var(--px-shadow);
      animation: skip-in 0.24s steps(3, end);
    }
    .skip__text { white-space: nowrap; }
    .skip__time { min-width: 3ch; font-family: var(--font-num); font-size: 1.35rem; line-height: 1; text-align: right; color: var(--px-gold-light); }
    .skip__btn {
      padding: 2px 10px;
      font-family: var(--font-ui);
      font-size: 0.95rem;
      color: var(--px-text);
      background: var(--px-wood-dark);
      border: 2px solid var(--px-wood-border);
      cursor: pointer;
    }
    .skip__btn--yes { color: #f4ffe8; background: var(--px-green); }
    .skip__btn:focus-visible { outline: 2px solid var(--px-gold-light); outline-offset: 2px; }
    @keyframes skip-in { from { transform: translateY(-8px); opacity: 0; } }
    @media (prefers-reduced-motion: reduce) { .skip { animation: none; } }
  `
})
export class SkipNotice {
  readonly session = inject(DuelSession);
  readonly seconds = computed(() => Math.ceil((this.session.skipLeftMs() ?? 0) / 1000));
  private readonly motion = injectMotion();

  constructor() {
    // A faixa desce do topo do editor.
    effect(() => {
      if (!this.session.mustAnswerSkip()) return;
      this.motion.afterRender((gsap, host) => {
        const strip = host.querySelector('.skip');
        if (strip) gsap.from(strip, { yPercent: -120, opacity: 0, duration: 0.35, ease: 'back.out(1.8)', clearProps: 'transform,opacity' });
      });
    });
  }

  answer(accept: boolean): void {
    void this.session.answerSkip(accept);
  }
}
