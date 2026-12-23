import { Component, computed, effect, inject, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DuelPlayerDto } from '../../../../../../core/api/duel.models';
import { DuelSession } from '../../../../../../services/duel-session';
import { SheetPreview } from '../../../../../../shared/sheet-preview/sheet-preview';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { formatClock } from '../../duel-format';
import { injectMotion } from '../../../../../../shared/motion/motion';
import { TICK_FROM_SECONDS } from '../../duel-sfx';

const BUBBLE_MS = 5000;

// Placar: você à esquerda (azul), o cronômetro da rodada no centro e o oponente à direita (vermelho).
@Component({
  selector: 'app-duel-header',
  standalone: true,
  imports: [SheetPreview, PxIcon],
  host: { id: 'duel-header' },
  templateUrl: './duel-header.html',
  styleUrl: './duel-header.css'
})
export class DuelHeader {
  readonly session = inject(DuelSession);
  private readonly motion = injectMotion();

  readonly clock = computed(() => formatClock(this.session.remainingMs()));
  // No último minuto o cronômetro fica vermelho e pisca de leve.
  readonly urgent = computed(() => {
    const left = this.session.remainingMs();
    return left !== null && left <= 60_000 && !this.session.finished();
  });
  // Rodadas para vencer: 2 (melhor de 3), 1 no Style (empate vai para outra rodada), 3 marcos na colocação.
  readonly pips = computed(() => Array.from({ length: this.session.isPlacement() ? 3 : this.session.isStyle() ? 1 : 2 }, (_, i) => i));

  // A última fala do oponente aparece como balão por alguns segundos.
  readonly bubble = computed(() => {
    const opponent = this.session.opponent();
    if (!opponent) return null;
    const last = [...this.session.chat()].reverse().find(m => m.fromUserId === opponent.userId);
    if (!last) return null;
    return this.session.serverNowMs() - Date.parse(last.at) < BUBBLE_MS ? last.text : null;
  });

  constructor() {
    this.session.visualEvents.pipe(takeUntilDestroyed()).subscribe(event => {
      if (event.type === 'roundResult') this.hit(event.youWon);
      else if (event.type === 'clash' || event.type === 'problemSwap') this.newRound();
    });

    // Últimos segundos: o cronômetro dá um pulso a cada segundo.
    let last: number | null = null;
    effect(() => {
      const ms = this.session.remainingMs();
      const second = ms === null ? null : Math.ceil(ms / 1000);
      if (second !== last && second !== null && second > 0 && second <= TICK_FROM_SECONDS) untracked(() => this.pulse());
      last = second;
    });
  }

  // Quem venceu salta; quem perdeu leva o golpe. A bolinha nova da série acende.
  private hit(youWon: boolean): void {
    this.motion.afterRender((gsap, host) => {
      const winner = host.querySelector(youWon ? '.portrait--me' : '.portrait--opponent');
      const loser = host.querySelector(youWon ? '.portrait--opponent' : '.portrait--me');
      const pip = host.querySelectorAll(youWon ? '.side--me .pip--won' : '.side--opponent .pip--won');
      if (winner) gsap.fromTo(winner, { y: 0 }, { y: -14, duration: 0.18, yoyo: true, repeat: 3, ease: 'power2.out', clearProps: 'transform' });
      if (loser) {
        gsap.fromTo(loser, { x: 0 }, { keyframes: { x: [0, -10, 9, -7, 5, -3, 0] }, duration: 0.5, ease: 'none', clearProps: 'transform' });
        gsap.fromTo(loser, { filter: 'brightness(2.2) saturate(0)' }, { filter: 'none', duration: 0.5, clearProps: 'filter' });
      }
      const fresh = pip[pip.length - 1];
      if (fresh) gsap.fromTo(fresh, { scale: 0, rotate: -90 }, { scale: 1, rotate: 0, duration: 0.55, ease: 'back.out(3)', clearProps: 'transform' });
    });
  }

  private newRound(): void {
    this.motion.afterRender((gsap, host) => {
      const label = host.querySelector('.center__round');
      if (label) gsap.fromTo(label, { scale: 1.8, opacity: 0, rotateX: 90 }, { scale: 1, opacity: 1, rotateX: 0, duration: 0.5, ease: 'back.out(2)', clearProps: 'all' });
    });
  }

  private pulse(): void {
    void this.motion.run((gsap, host) => {
      const timer = host.querySelector('.timer');
      if (timer) gsap.fromTo(timer, { scale: 1.12 }, { scale: 1, duration: 0.4, ease: 'power2.out', clearProps: 'transform' });
    });
  }

  hasSkin(player: DuelPlayerDto | null): boolean {
    return !!player?.skin && player.skin !== 'silhueta';
  }

  leagueLabel(player: DuelPlayerDto): string {
    if (player.isBot) return 'BOT';
    return player.league ? player.league.toUpperCase() : '';
  }
}
