import { Component, DestroyRef, ElementRef, PLATFORM_ID, afterNextRender, inject, input } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';

export const SPLIT_PREFIX = 'devmania:split:';
export const SPLIT_STEP = 16;

// Divisória arrastável entre dois painéis de um grid: muda a variável de largura (ex.: --duel-left) no contêiner.
// Arrastar, setas do teclado (±16 px) ou duplo clique para voltar ao padrão; o tamanho fica salvo no navegador.
@Component({
  selector: 'app-split-handle',
  standalone: true,
  template: '<span class="split-handle__grip" aria-hidden="true"></span>',
  styleUrl: './split-handle.css',
  host: {
    role: 'separator',
    tabindex: '0',
    'aria-orientation': 'vertical',
    '[attr.aria-label]': 'label()',
    '[attr.aria-valuemin]': 'min()',
    '[attr.aria-valuemax]': 'max()',
    '[class.split-handle--right]': "edge() === 'right'",
    title: 'Arraste para aumentar ou diminuir (duplo clique volta ao padrão)',
    '(pointerdown)': 'start($event)',
    '(keydown)': 'onKey($event)',
    '(dblclick)': 'reset()'
  }
})
export class SplitHandle {
  // Seletor do contêiner (ancestral) onde mora a variável de largura, e do painel que a divisória redimensiona.
  readonly containerSelector = input.required<string>();
  readonly panelSelector = input.required<string>();
  readonly variable = input.required<string>();
  // 'left': o painel fica à esquerda da divisória (arrastar para a direita aumenta). 'right': o contrário.
  readonly edge = input<'left' | 'right'>('left');
  readonly min = input(200);
  readonly max = input(640);
  readonly storageKey = input.required<string>();
  readonly label = input('Redimensionar painel');

  private readonly document = inject(DOCUMENT);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly el = inject(ElementRef).nativeElement as HTMLElement;

  private container(): HTMLElement | null {
    return this.el.closest<HTMLElement>(this.containerSelector());
  }

  private panelWidth(): number {
    return this.container()?.querySelector<HTMLElement>(this.panelSelector())?.getBoundingClientRect().width ?? 0;
  }
  private startX = 0;
  private startWidth = 0;
  private readonly move = (event: PointerEvent) => this.drag(event);
  private readonly stop = () => this.end();

  constructor() {
    afterNextRender(() => {
      const saved = this.read();
      if (saved !== null) this.apply(saved, false);
    });
    inject(DestroyRef).onDestroy(() => this.end());
  }

  start(event: PointerEvent): void {
    if (!this.browser || event.button !== 0) return;
    event.preventDefault();
    this.startX = event.clientX;
    this.startWidth = this.panelWidth();
    this.container()?.classList.add('is-resizing');
    this.document.addEventListener('pointermove', this.move);
    this.document.addEventListener('pointerup', this.stop);
    this.document.addEventListener('pointercancel', this.stop);
  }

  onKey(event: KeyboardEvent): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    event.preventDefault();
    const towardPanel = (event.key === 'ArrowLeft') === (this.edge() === 'left');
    const width = this.panelWidth();
    this.apply(width + (towardPanel ? -SPLIT_STEP : SPLIT_STEP));
  }

  reset(): void {
    this.container()?.style.removeProperty(this.variable());
    try {
      localStorage.removeItem(SPLIT_PREFIX + this.storageKey());
    } catch {
      // Sem armazenamento: só nesta visita.
    }
  }

  private drag(event: PointerEvent): void {
    const dx = event.clientX - this.startX;
    this.apply(this.startWidth + (this.edge() === 'left' ? dx : -dx));
  }

  private end(): void {
    this.container()?.classList.remove('is-resizing');
    this.document.removeEventListener('pointermove', this.move);
    this.document.removeEventListener('pointerup', this.stop);
    this.document.removeEventListener('pointercancel', this.stop);
  }

  // Aplica a largura (dentro dos limites) e salva.
  apply(width: number, save = true): number {
    const clamped = Math.round(Math.max(this.min(), Math.min(this.max(), width)));
    this.container()?.style.setProperty(this.variable(), `${clamped}px`);
    if (save) {
      try {
        localStorage.setItem(SPLIT_PREFIX + this.storageKey(), String(clamped));
      } catch {
        // Sem armazenamento: só nesta visita.
      }
    }
    return clamped;
  }

  private read(): number | null {
    try {
      const raw = localStorage.getItem(SPLIT_PREFIX + this.storageKey());
      const value = raw === null ? NaN : Number(raw);
      return Number.isFinite(value) ? value : null;
    } catch {
      return null;
    }
  }
}
