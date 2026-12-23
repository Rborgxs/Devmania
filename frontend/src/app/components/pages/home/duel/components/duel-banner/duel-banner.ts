import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DuelSession, DuelVisualEvent } from '../../../../../../services/duel-session';
import { injectMotion } from '../../../../../../shared/motion/motion';

export const BANNER_MS = 2000;
export const FORFEIT_BANNER_MS = 2600;

export type BannerKind = 'won' | 'lost' | 'skipped' | 'forfeit-win' | 'forfeit-loss';

export interface Banner {
  kind: BannerKind;
  title: string;
  subtitle: string;
  you: number;
  them: number;
}

// Faixa grande entre as rodadas: vencida, perdida, pulada e desistência. Com reduzir animações, só texto e placar.
@Component({
  selector: 'app-duel-banner',
  standalone: true,
  templateUrl: './duel-banner.html',
  styleUrl: './duel-banner.css'
})
export class DuelBanner {
  private readonly session = inject(DuelSession);
  readonly banner = signal<Banner | null>(null);
  // Estrelas da vitória: 2 rodadas (1 no Style, que se decide numa rodada só).
  get stars(): number[] {
    return Array.from({ length: this.session.isStyle() ? 1 : 2 }, (_, i) => i);
  }
  private timer: ReturnType<typeof setTimeout> | null = null;
  private readonly motion = injectMotion();

  constructor() {
    this.session.visualEvents.pipe(takeUntilDestroyed()).subscribe(event => this.onEvent(event));
    inject(DestroyRef).onDestroy(() => this.clear());
  }

  private onEvent(event: DuelVisualEvent): void {
    const you = this.session.me()?.roundsWon ?? 0;
    const them = this.session.opponent()?.roundsWon ?? 0;
    const rival = this.session.opponent()?.displayName ?? 'O adversário';
    if (event.type === 'roundResult') {
      this.show({
        kind: event.youWon ? 'won' : 'lost',
        title: event.youWon ? 'Rodada vencida!' : 'Rodada perdida',
        subtitle: `Rodada ${event.round} · série ${you} × ${them}`,
        you,
        them
      }, BANNER_MS);
    } else if (event.type === 'problemSwap' && event.reason === 'Skipped') {
      this.show({ kind: 'skipped', title: 'Rodada pulada', subtitle: 'Os dois aceitaram: desafio novo, cronômetro cheio.', you, them }, BANNER_MS);
    } else if (event.type === 'matchEnd' && event.reason === 'Forfeit') {
      const won = event.result === 'Victory';
      this.show({
        kind: won ? 'forfeit-win' : 'forfeit-loss',
        title: won ? `${rival} desistiu` : 'Você desistiu',
        subtitle: won ? `Vitória por desistência · ${you} × ${them}` : `Derrota por desistência · ${you} × ${them}`,
        you,
        them
      }, FORFEIT_BANNER_MS);
    }
  }

  private show(banner: Banner, ms: number): void {
    this.clear();
    this.banner.set(banner);
    this.timer = setTimeout(() => this.banner.set(null), ms);
    this.animate(ms);
  }

  // A faixa entra varrendo, as estrelas acendem uma a uma, o X carimba e a faixa sai antes do tempo acabar.
  private animate(ms: number): void {
    this.motion.afterRender((gsap, host) => {
      const strip = host.querySelector('.banner__strip');
      if (!strip) return;
      const tl = gsap.timeline();
      tl.fromTo(strip, { xPercent: -100, opacity: 0 }, { xPercent: 0, opacity: 1, duration: 0.45, ease: 'expo.out' });
      tl.from(host.querySelector('.banner__title'), { scale: 1.6, opacity: 0, duration: 0.35, ease: 'back.out(2.5)' }, '-=0.15');
      const stars = host.querySelectorAll('.rpg-star');
      if (stars.length) tl.from(stars, { scale: 0, rotate: -120, duration: 0.3, stagger: 0.12, ease: 'back.out(3)' }, '-=0.1');
      const mark = host.querySelector('.banner__mark');
      if (mark) tl.from(mark, { scale: 3.2, rotate: -25, opacity: 0, duration: 0.25, ease: 'power4.in' }, 0.3);
      tl.to(strip, { xPercent: 100, opacity: 0, duration: 0.35, ease: 'power2.in' }, Math.max(0.9, ms / 1000 - 0.4));
    });
  }

  private clear(): void {
    if (this.timer) clearTimeout(this.timer);
    this.timer = null;
  }
}
