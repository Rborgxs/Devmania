/**
 * Animações do duelo com GSAP (seção 13.6): embate no início de cada rodada e vitória/derrota da
 * rodada, no estilo das batalhas de Pokémon, mais a entrada do pop-up de recompensas.
 *
 * O GSAP é carregado só no navegador, na primeira animação. Com "reduzir movimento" ligado no
 * sistema, cada animação vira só o estado final, sem movimento.
 */

/** Elementos do palco de animação da tela do duelo. */
export interface DuelStage {
  /** Camada que cobre a tela durante a animação. */
  root: HTMLElement;
  /** Personagem do jogador (esquerda) e do adversário (direita). */
  left: HTMLElement;
  right: HTMLElement;
  /** Clarão branco da colisão. */
  flash: HTMLElement;
  /** Texto grande ("Rodada 2", "Vitória!"). */
  banner: HTMLElement;
  /** Barras de vida, uma por lado. */
  leftHp: HTMLElement;
  rightHp: HTMLElement;
}

type Gsap = typeof import('gsap').gsap;

let gsapPromise: Promise<Gsap> | null = null;

function loadGsap(): Promise<Gsap> {
  gsapPromise ??= import('gsap').then(m => m.gsap);
  return gsapPromise;
}

export function prefersReducedMotion(): boolean {
  return typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;
}

/** Embate: os dois entram pelas laterais, se encaram, colidem no centro com tremor e clarão. */
export async function playClash(stage: DuelStage, round: number): Promise<void> {
  stage.banner.textContent = `Rodada ${round}`;

  if (prefersReducedMotion()) {
    await holdBanner(stage, 900);
    return;
  }

  const gsap = await loadGsap();
  const timeline = gsap.timeline();
  timeline
    .set(stage.root, { autoAlpha: 1 })
    .set([stage.leftHp, stage.rightHp], { scaleX: 1, transformOrigin: 'left center' })
    .set(stage.flash, { autoAlpha: 0 })
    .set(stage.banner, { autoAlpha: 0, scale: 0.6 })
    // Entrada
    .fromTo(stage.left, { xPercent: -160, autoAlpha: 0 }, { xPercent: 0, autoAlpha: 1, duration: 0.45, ease: 'power3.out' }, 0)
    .fromTo(stage.right, { xPercent: 160, autoAlpha: 0 }, { xPercent: 0, autoAlpha: 1, duration: 0.45, ease: 'power3.out' }, 0)
    // Encaram
    .to([stage.left, stage.right], { y: -6, duration: 0.15, yoyo: true, repeat: 3, ease: 'sine.inOut' })
    // Colidem
    .to(stage.left, { xPercent: 55, duration: 0.18, ease: 'power4.in' }, '>-0.05')
    .to(stage.right, { xPercent: -55, duration: 0.18, ease: 'power4.in' }, '<')
    .to(stage.flash, { autoAlpha: 0.9, duration: 0.06 })
    .to(stage.root, { x: '+=10', duration: 0.04, yoyo: true, repeat: 5, ease: 'none' }, '<')
    .to(stage.flash, { autoAlpha: 0, duration: 0.25 })
    .to(stage.left, { xPercent: 0, duration: 0.3, ease: 'back.out(2)' }, '<')
    .to(stage.right, { xPercent: 0, duration: 0.3, ease: 'back.out(2)' }, '<')
    .to(stage.banner, { autoAlpha: 1, scale: 1, duration: 0.3, ease: 'back.out(2.5)' }, '<')
    .to(stage.root, { autoAlpha: 0, duration: 0.3, delay: 0.55 });

  await timeline.then();
  gsap.set(stage.root, { x: 0 });
}

/** Fim da rodada: o vencedor golpeia, a barra de vida do outro cai e ele é derrotado. */
export async function playRoundResult(stage: DuelStage, youWon: boolean): Promise<void> {
  stage.banner.textContent = youWon ? 'Rodada vencida!' : 'Rodada perdida';

  if (prefersReducedMotion()) {
    await holdBanner(stage, 1200);
    return;
  }

  const attacker = youWon ? stage.left : stage.right;
  const defender = youWon ? stage.right : stage.left;
  const defenderHp = youWon ? stage.rightHp : stage.leftHp;
  const direction = youWon ? 1 : -1;

  const gsap = await loadGsap();
  const timeline = gsap.timeline();
  timeline
    .set(stage.root, { autoAlpha: 1 })
    .set([stage.left, stage.right], { autoAlpha: 1, xPercent: 0, rotation: 0, y: 0 })
    .set([stage.leftHp, stage.rightHp], { scaleX: 1, transformOrigin: 'left center' })
    .set(stage.banner, { autoAlpha: 0, scale: 0.6 })
    // Golpe
    .to(attacker, { xPercent: 40 * direction, duration: 0.2, ease: 'power4.in' })
    .to(stage.flash, { autoAlpha: 0.7, duration: 0.05 })
    .to(defender, { x: 8 * direction, duration: 0.05, yoyo: true, repeat: 5, ease: 'none' }, '<')
    .to(stage.flash, { autoAlpha: 0, duration: 0.2 })
    .to(attacker, { xPercent: 0, duration: 0.25, ease: 'power2.out' }, '<')
    // Barra de vida caindo
    .to(defenderHp, { scaleX: 0, duration: 0.6, ease: 'power2.in' }, '<')
    // Derrotado
    .to(defender, { rotation: 90 * direction, y: 30, autoAlpha: 0.35, duration: 0.45, ease: 'power2.in' })
    .to(stage.banner, { autoAlpha: 1, scale: 1, duration: 0.3, ease: 'back.out(2.5)' }, '<')
    .to(stage.root, { autoAlpha: 0, duration: 0.3, delay: 0.8 });

  await timeline.then();
  gsap.set([stage.left, stage.right, defender], { x: 0, rotation: 0, y: 0, autoAlpha: 1 });
}

/** Faixa curta quando o problema é trocado (tempo esgotado ou pulo aceito). */
export async function playBanner(element: HTMLElement): Promise<void> {
  if (prefersReducedMotion()) {
    element.style.visibility = 'visible';
    element.style.opacity = '1';
    await wait(1500);
    element.style.visibility = 'hidden';
    return;
  }

  const gsap = await loadGsap();
  await gsap
    .timeline()
    .fromTo(element, { autoAlpha: 0, y: -16 }, { autoAlpha: 1, y: 0, duration: 0.3, ease: 'power2.out' })
    .to(element, { autoAlpha: 0, y: -16, duration: 0.3, delay: 1.4 })
    .then();
}

/** Entrada do pop-up de recompensas: o cartão cresce e o ouro conta de 0 até o valor ganho. */
export async function playRewardEntrance(card: HTMLElement, goldElement: HTMLElement | null, gold: number): Promise<void> {
  if (prefersReducedMotion()) {
    if (goldElement) goldElement.textContent = `+${gold}`;
    return;
  }

  const gsap = await loadGsap();
  const counter = { value: 0 };
  const timeline = gsap.timeline();
  timeline.fromTo(card, { autoAlpha: 0, scale: 0.7, y: 30 }, { autoAlpha: 1, scale: 1, y: 0, duration: 0.45, ease: 'back.out(1.8)' });
  if (goldElement) {
    timeline.to(counter, {
      value: gold,
      duration: 0.8,
      ease: 'power1.out',
      onUpdate: () => {
        goldElement.textContent = `+${Math.round(counter.value)}`;
      }
    });
  }
  await timeline.then();
}

async function holdBanner(stage: DuelStage, ms: number): Promise<void> {
  stage.root.style.visibility = 'visible';
  stage.root.style.opacity = '1';
  stage.banner.style.visibility = 'visible';
  stage.banner.style.opacity = '1';
  await wait(ms);
  stage.root.style.visibility = 'hidden';
  stage.root.style.opacity = '0';
}

function wait(ms: number): Promise<void> {
  return new Promise(resolve => setTimeout(resolve, ms));
}
