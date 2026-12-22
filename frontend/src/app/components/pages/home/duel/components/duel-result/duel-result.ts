import { Component, computed, effect, inject } from '@angular/core';
import { Router } from '@angular/router';
import { DuelSession } from '../../../../../../services/duel-session';
import { MatchEndReason, MatchRewardDto } from '../../../../../../core/api/duel.models';
import { BattleScene, BattleSceneVariant } from '../../../../../../shared/battle-scene/battle-scene';
import { difficultyLabel } from '../../duel-format';
import { SfxDirective } from '../../../../../../shared/sfx/sfx.directive';
import { Gsap, injectMotion } from '../../../../../../shared/motion/motion';

const SPARKS = 26;

@Component({
  selector: 'app-duel-result',
  standalone: true,
  imports: [BattleScene, SfxDirective],
  host: { id: 'duel-result' },
  templateUrl: './duel-result.html',
  styleUrl: './duel-result.css'
})
export class DuelResult {
  readonly session = inject(DuelSession);
  private readonly router = inject(Router);

  readonly reward = this.session.reward;
  readonly summary = this.session.summary;
  private readonly motion = injectMotion();

  readonly title = computed(() => {
    const reward = this.reward();
    if (reward) {
      switch (reward.result) {
        case 'Victory':
          return 'Vitória!';
        case 'Defeat':
          return 'Derrota';
        case 'Annulled':
          return 'Partida anulada';
        case 'PlacementCompleted':
          return 'Colocação concluída!';
      }
    }
    const summary = this.summary();
    if (summary) {
      if (!summary.winnerId) return 'Partida encerrada';
      return summary.winnerId === this.session.you() ? 'Vitória!' : 'Partida encerrada';
    }
    return '';
  });

  readonly defeat = computed(() => this.reward()?.result === 'Defeat');

  readonly reasonText = computed(() => {
    const reward = this.reward();
    return reward ? reasonLabel(reward, this.session.you()) : null;
  });

  readonly scoreText = computed(() => {
    const reward = this.reward();
    const me = this.session.you();
    if (!reward || !me) return null;
    const mine = reward.score[me] ?? 0;
    const theirs = Object.entries(reward.score).find(([id]) => id !== me)?.[1] ?? 0;
    return `${mine} × ${theirs}`;
  });

  readonly solvedText = computed(() => {
    const placement = this.reward()?.placement;
    if (!placement) return null;
    return placement.solved.length ? placement.solved.map(difficultyLabel).join(', ') : 'nenhum';
  });

  // Vitória e derrota viram a cena de embate; desistência e queda, a cena da bandeira branca.
  // Colocação, partida anulada e partida já encerrada continuam no cartão.
  readonly scene = computed<BattleSceneVariant | null>(() => {
    const reward = this.reward();
    if (!reward || (reward.result !== 'Victory' && reward.result !== 'Defeat')) return null;
    return reward.reason === 'Forfeit' || reward.reason === 'Disconnected' ? 'forfeit' : 'result';
  });

  readonly won = computed(() => this.reward()?.result === 'Victory');
  readonly score = computed<[number, number] | null>(() => {
    const reward = this.reward();
    const me = this.session.you();
    if (!reward || !me) return null;
    const theirs = Object.entries(reward.score).find(([id]) => id !== me)?.[1] ?? 0;
    return [reward.score[me] ?? 0, theirs];
  });

  // Duelo de guilda e torneio: sem selos de rating e sem bits.
  readonly myDelta = computed(() => (this.unranked() ? null : this.reward()?.ratingDelta ?? null));
  readonly opponentDelta = computed(() => (this.unranked() ? null : this.reward()?.opponentRatingDelta ?? null));
  readonly bits = computed(() => (this.session.kind() === 'Ranked' && this.reward()?.bitsCounted ? this.reward()!.bits : null));

  ratingDeltaText(delta: number | null): string {
    if (delta === null) return '';
    return delta > 0 ? `+${delta}` : `${delta}`;
  }

  readonly unranked = computed(() => this.session.kind() === 'Friendly' || this.session.kind() === 'Tournament');

  constructor() {
    let shown = false;
    effect(() => {
      const visible = !!this.reward() || !!this.summary();
      if (visible && !shown) this.celebrate();
      shown = visible;
    });
  }

  // Entrada do resultado: painel e prêmios saltam, os números contam; vitória solta faíscas, derrota treme.
  private celebrate(): void {
    this.motion.afterRender((gsap, host) => {
      const panel = host.querySelector('.duel-result, .plaque');
      if (panel) gsap.from(panel, { scale: 0.6, rotate: -4, opacity: 0, duration: 0.55, ease: 'back.out(2)', clearProps: 'transform,opacity' });
      const items = host.querySelectorAll('.plaque__item, .seal, .duel-result__big');
      if (items.length) gsap.from(items, { y: 18, scale: 0.4, opacity: 0, duration: 0.4, stagger: 0.12, delay: 0.35, ease: 'back.out(3)', clearProps: 'transform,opacity' });
      host.querySelectorAll('.plaque__item').forEach(item => countUp(gsap, item, 0.5));
      if (this.won()) sparks(gsap, host);
      else if (this.defeat()) {
        const target = host.querySelector('.scene, .duel-result');
        if (target) gsap.fromTo(target, { x: 0 }, { keyframes: { x: [0, -12, 10, -8, 6, -3, 0] }, duration: 0.55, delay: 0.2, clearProps: 'transform' });
      }
    });
  }

  backToArena(): void {
    void this.router.navigateByUrl(this.session.kind() === 'Friendly' ? '/guilda' : '/arena');
  }
}

function reasonLabel(reward: MatchRewardDto, you: string | null): string {
  const won = reward.result === 'Victory';
  const map: Record<MatchEndReason, string> = {
    RoundsWon: won ? 'Você venceu 2 rodadas.' : 'O adversário venceu 2 rodadas.',
    Forfeit: won ? 'O adversário desistiu.' : 'Você desistiu da partida.',
    Disconnected: won ? 'O adversário caiu e não voltou em 30 segundos.' : 'Você ficou mais de 30 segundos desconectado.',
    Annulled: 'A partida não teve efeito no rating.',
    PlacementCompleted: 'Os 3 desafios da colocação terminaram.'
  };
  return you ? map[reward.reason] : '';
}

// Conta o "+N" do texto de 0 até N e termina no mesmo texto que o template escreveu.
function countUp(gsap: Gsap, item: Element, delay: number): void {
  const node = [...item.childNodes].reverse().find(n => n.nodeType === Node.TEXT_NODE && /\d/.test(n.textContent ?? ''));
  if (!node) return;
  const final = node.textContent ?? '';
  const match = final.match(/^(\D*)(\d+)(.*)$/s);
  if (!match) return;
  const counter = { n: 0 };
  gsap.to(counter, {
    n: Number(match[2]),
    duration: 0.9,
    delay,
    ease: 'power2.out',
    onUpdate: () => (node.textContent = `${match[1]}${Math.round(counter.n)}${match[3]}`),
    onComplete: () => (node.textContent = final)
  });
}

// Faíscas em pixel saindo do centro; removidas no fim.
function sparks(gsap: Gsap, host: HTMLElement): void {
  const layer = document.createElement('div');
  layer.className = 'duel-result__sparks';
  layer.setAttribute('aria-hidden', 'true');
  host.appendChild(layer);
  const colors = ['#f3d27a', '#e0b84a', '#ffffff', '#7fd38a'];
  const pieces = Array.from({ length: SPARKS }, (_, i) => {
    const el = document.createElement('i');
    el.style.background = colors[i % colors.length];
    layer.appendChild(el);
    return el;
  });
  gsap.fromTo(
    pieces,
    { x: 0, y: 0, opacity: 1, scale: 1 },
    {
      x: () => gsap.utils.random(-320, 320),
      y: () => gsap.utils.random(-260, 120),
      rotate: () => gsap.utils.random(-180, 180),
      opacity: 0,
      scale: () => gsap.utils.random(0.6, 1.6),
      duration: () => gsap.utils.random(0.9, 1.5),
      delay: 0.3,
      ease: 'power3.out',
      stagger: 0.015,
      onComplete: () => layer.remove()
    }
  );
}
