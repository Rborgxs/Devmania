import { Component, computed, inject, input, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Difficulty, QuestSummary } from '../../../../../../core/api/api.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

const LABEL: Record<Difficulty, string> = { Easy: 'Fácil', Medium: 'Médio', Hard: 'Difícil' };
const IMAGE: Record<Difficulty, string> = {
  Easy: '/assets/backgrounds/bg_quest_3.jpeg',
  Medium: '/assets/backgrounds/bg_quest_2.jpeg',
  Hard: '/assets/backgrounds/bg_quest_1.jpeg'
};
// Arrasto mínimo, em px, para passar de quest.
export const SWIPE_THRESHOLD = 40;

// Quests do dia num trilho: setas, bolinhas, teclado (← →) e arrastar/deslizar.
@Component({
  selector: 'app-quest-carousel',
  standalone: true,
  imports: [RouterLink, PxIcon],
  host: { '(document:keydown)': 'onKeydown($event)' },
  templateUrl: './quest-carousel.html',
  styleUrl: './quest-carousel.css'
})
export class QuestCarousel {
  readonly quests = input.required<QuestSummary[]>();
  private readonly document = inject(DOCUMENT);

  readonly index = signal(0);
  readonly current = computed<QuestSummary | null>(() => this.quests()[Math.min(this.index(), this.quests().length - 1)] ?? null);

  // Deslocamento do arrasto em andamento, em px.
  readonly drag = signal(0);
  private dragStart: number | null = null;

  readonly trackTransform = computed(() => `translateX(calc(${-this.index() * 100}% + ${this.drag()}px))`);

  previous(): void {
    const count = this.quests().length;
    if (count > 0) this.index.update(i => (i - 1 + count) % count);
  }

  next(): void {
    const count = this.quests().length;
    if (count > 0) this.index.update(i => (i + 1) % count);
  }

  go(index: number): void {
    this.index.set(index);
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
    if (this.quests().length < 2 || (event.target as Element | null)?.closest('a, button')) return;
    this.dragStart = event.clientX;
    (event.currentTarget as Element).setPointerCapture?.(event.pointerId);
  }

  onPointerMove(event: PointerEvent): void {
    if (this.dragStart !== null) this.drag.set(event.clientX - this.dragStart);
  }

  onPointerUp(event: PointerEvent): void {
    if (this.dragStart === null) return;
    const dx = event.clientX - this.dragStart;
    this.dragStart = null;
    this.drag.set(0);
    if (dx <= -SWIPE_THRESHOLD) this.next();
    else if (dx >= SWIPE_THRESHOLD) this.previous();
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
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
