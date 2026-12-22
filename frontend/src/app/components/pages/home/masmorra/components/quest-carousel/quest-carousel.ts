import { Component, computed, inject, input, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Difficulty, QuestSummary } from '../../../../../../core/api/api.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

const LABEL: Record<Difficulty, string> = { Easy: 'FÁCIL', Medium: 'MÉDIA', Hard: 'DIFÍCIL' };

// Quests do dia, uma por vez: botões ‹ ›, bolinhas e as setas do teclado.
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
  readonly current = computed<QuestSummary | null>(() => this.quests()[this.index()] ?? null);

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

  onKeydown(event: KeyboardEvent): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    const target = event.target instanceof Element ? event.target : null;
    // Não rouba as setas de campos, abas nem de um pop-up aberto.
    if (target?.closest('input, textarea, select, [contenteditable="true"], [role="tab"], [role="dialog"]')) return;
    if (this.document.querySelector('[aria-modal="true"]')) return;

    event.preventDefault();
    if (event.key === 'ArrowLeft') this.previous();
    else this.next();
  }
}
