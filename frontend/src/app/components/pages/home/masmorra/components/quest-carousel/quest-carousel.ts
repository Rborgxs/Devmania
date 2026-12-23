import { Component, DestroyRef, PLATFORM_ID, computed, inject, input, signal } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Difficulty, QuestSummary } from '../../../../../../core/api/api.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

const LABEL: Record<Difficulty, string> = { Easy: 'Fácil', Medium: 'Média', Hard: 'Difícil' };
const IMAGE: Record<Difficulty, string> = {
  Easy: '/assets/backgrounds/bg_quest_3.jpeg',
  Medium: '/assets/backgrounds/bg_quest_2.jpeg',
  Hard: '/assets/backgrounds/bg_quest_1.jpeg'
};
// Arrasto mínimo, em px, para passar de quest.
export const SWIPE_THRESHOLD = 40;
// O carrossel passa sozinho a cada AUTOPLAY_MS (pausa com o mouse em cima, com o foco dentro ou com a aba oculta).
export const AUTOPLAY_MS = 6000;

// Quests do dia num card largo no mesmo formato do desafio semanal (imagem com degradê, título grande e ações embaixo):
// uma quest por vez, passando com as setas, as bolinhas, o teclado (← →) ou arrastando.
@Component({
  selector: 'app-quest-carousel',
  standalone: true,
  imports: [RouterLink, PxIcon],
  host: {
    '(document:keydown)': 'onKeydown($event)',
    '(mouseenter)': 'paused.set(true)',
    '(mouseleave)': 'paused.set(false)',
    '(focusin)': 'paused.set(true)',
    '(focusout)': 'paused.set(false)'
  },
  templateUrl: './quest-carousel.html',
  styleUrl: './quest-carousel.css'
})
export class QuestCarousel {
  readonly quests = input.required<QuestSummary[]>();
  private readonly document = inject(DOCUMENT);

  readonly index = signal(0);
  readonly current = computed<QuestSummary | null>(() => this.quests()[Math.min(this.index(), this.quests().length - 1)] ?? null);
  readonly many = computed(() => this.quests().length > 1);

  private dragStart: number | null = null;
  readonly paused = signal(false);
  private timer: ReturnType<typeof setInterval> | null = null;
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  constructor() {
    if (!this.browser) return;
    this.restartTimer();
    inject(DestroyRef).onDestroy(() => this.stopTimer());
  }

  previous(): void {
    const count = this.quests().length;
    if (count > 1) this.index.update(i => (i - 1 + count) % count);
    this.restartTimer();
  }

  next(): void {
    this.advance();
    this.restartTimer();
  }

  go(index: number): void {
    this.index.set(index);
    this.restartTimer();
  }

  // Passo automático: não passa com o mouse em cima, com o foco dentro, com um pop-up aberto ou com a aba oculta.
  private tick(): void {
    if (this.paused() || this.document.visibilityState === 'hidden' || this.visibleModal()) return;
    this.advance();
  }

  private advance(): void {
    const count = this.quests().length;
    if (count > 1) this.index.update(i => (i + 1) % count);
  }

  private restartTimer(): void {
    // Só no navegador: no servidor (SSR) um intervalo seguraria a renderização.
    if (!this.browser) return;
    this.stopTimer();
    this.timer = setInterval(() => this.tick(), AUTOPLAY_MS);
  }

  private stopTimer(): void {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  }

  label(difficulty: Difficulty | null): string {
    return difficulty ? LABEL[difficulty] : '';
  }

  level(difficulty: Difficulty | null): string {
    return difficulty?.toLowerCase() ?? 'easy';
  }

  image(quest: QuestSummary): string {
    return IMAGE[quest.difficulty ?? 'Easy'];
  }

  onPointerDown(event: PointerEvent): void {
    const target = event.target instanceof Element ? event.target : null;
    if (!this.many() || target?.closest('a, button')) return;
    this.dragStart = event.clientX;
  }

  onPointerUp(event: PointerEvent): void {
    if (this.dragStart === null) return;
    const dx = event.clientX - this.dragStart;
    this.dragStart = null;
    if (dx <= -SWIPE_THRESHOLD) this.next();
    else if (dx >= SWIPE_THRESHOLD) this.previous();
  }

  onKeydown(event: KeyboardEvent): void {
    if (!this.many() || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) return;
    const target = event.target instanceof Element ? event.target : null;
    // Não rouba as setas de campos, abas nem de um pop-up aberto (só conta diálogo visível).
    if (target?.closest('input, textarea, select, [contenteditable="true"], [role="tab"], [role="dialog"]')) return;
    if (this.visibleModal()) return;

    event.preventDefault();
    if (event.key === 'ArrowLeft') this.previous();
    else this.next();
  }

  private visibleModal(): boolean {
    const view = this.document.defaultView;
    return Array.from(this.document.querySelectorAll<HTMLElement>('[aria-modal="true"]')).some(el => {
      if (el.closest('[hidden]')) return false;
      const style = view?.getComputedStyle(el);
      return style?.display !== 'none' && style?.visibility !== 'hidden';
    });
  }
}
