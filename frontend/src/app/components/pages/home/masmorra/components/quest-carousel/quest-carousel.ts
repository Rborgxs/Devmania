import { Component, computed, inject, input, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Difficulty, QuestSummary } from '../../../../../../core/api/api.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

const LABEL: Record<Difficulty, string> = { Easy: 'Fácil', Medium: 'Média', Hard: 'Difícil' };
const IMAGE: Record<Difficulty, string> = {
  Easy: '/assets/backgrounds/bg_quest_3.jpeg',
  Medium: '/assets/backgrounds/bg_quest_2.jpeg',
  Hard: '/assets/backgrounds/bg_quest_1.jpeg'
};
// Cards por página: as diárias são três, lado a lado.
export const PAGE_SIZE = 3;
// Arrasto mínimo, em px, para passar de página.
export const SWIPE_THRESHOLD = 40;

// Quests do dia: 3 cards iguais lado a lado. Com mais de 3, vira carrossel de 3 em 3 (setas, bolinhas, ← → e arrastar).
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

  readonly page = signal(0);
  readonly pages = computed(() => Math.max(1, Math.ceil(this.quests().length / PAGE_SIZE)));
  readonly paged = computed(() => this.pages() > 1);
  readonly pageIndexes = computed(() => Array.from({ length: this.pages() }, (_, i) => i));
  readonly visible = computed(() => {
    const page = Math.min(this.page(), this.pages() - 1);
    return this.quests().slice(page * PAGE_SIZE, page * PAGE_SIZE + PAGE_SIZE);
  });

  private dragStart: number | null = null;

  previous(): void {
    if (this.paged()) this.page.update(p => (p - 1 + this.pages()) % this.pages());
  }

  next(): void {
    if (this.paged()) this.page.update(p => (p + 1) % this.pages());
  }

  go(page: number): void {
    this.page.set(page);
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
    if (!this.paged() || target?.closest('a, button')) return;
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
    if (!this.paged() || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) return;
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
