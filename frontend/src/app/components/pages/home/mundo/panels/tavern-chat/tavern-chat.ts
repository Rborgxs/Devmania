import { Component, ElementRef, computed, effect, input, output, signal, viewChild } from '@angular/core';
import { ChatLine } from '../../../../../../core/api/world.models';
import { SheetPreview } from '../../../../../../shared/sheet-preview/sheet-preview';

export const CHAT_MAX = 200;
export const CHAT_HISTORY = 50;

export type TavernFeedItem =
  | { kind: 'line'; id: string; line: ChatLine }
  | { kind: 'notice'; id: string; text: string };

const NAME_COLORS = ['#7fa7e8', '#8fe39a', '#ff8a7a', '#f3d27a', '#c9a8ff', '#f0a070'];

// Chat de sala (mesa da Taberna ou casa): histórico, avisos de entrada e saída e o campo com o contador.
@Component({
  selector: 'app-tavern-chat',
  standalone: true,
  imports: [SheetPreview],
  host: { '[class.chat-compact]': 'compact()' },
  templateUrl: './tavern-chat.html',
  styleUrl: './tavern-chat.css'
})
export class TavernChat {
  readonly feed = input.required<TavernFeedItem[]>();
  readonly table = input.required<string>();
  readonly myId = input<string | null>(null);
  readonly skins = input<ReadonlyMap<string, string>>(new Map());
  readonly error = input<string | null>(null);
  // Textos da casa; sem eles, os da mesa da Taberna.
  readonly heading = input('Chat da mesa');
  // Versão enxuta (Guilda): sem o título grande, mensagens e campo menores, para caber mais histórico.
  readonly compact = input(false);
  readonly placeholder = input<string | null>(null);
  readonly inputLabel = input('Mensagem para a mesa');
  // Guilda: cor e selo de cargo por jogador.
  readonly nameColors = input<ReadonlyMap<string, string>>(new Map());
  readonly badges = input<ReadonlyMap<string, string>>(new Map());
  // Taberna: o canal Geral (todas as salas) numa aba ao lado da mesa, aberta ao entrar.
  readonly generalFeed = input<TavernFeedItem[] | null>(null);
  readonly send = output<string>();
  readonly sendGeneral = output<string>();

  readonly tab = signal<'geral' | 'mesa'>('geral');
  readonly onGeneral = computed(() => this.generalFeed() !== null && this.tab() === 'geral');
  readonly shown = computed(() => (this.onGeneral() ? this.generalFeed()! : this.feed()));

  readonly draft = signal('');
  readonly max = CHAT_MAX;
  readonly history = CHAT_HISTORY;
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  constructor() {
    effect(() => {
      this.shown();
      const el = this.list()?.nativeElement;
      if (el) queueMicrotask(() => (el.scrollTop = el.scrollHeight));
    });
  }

  selectTab(tab: 'geral' | 'mesa'): void {
    this.tab.set(tab);
  }

  onTabKey(event: KeyboardEvent): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    event.preventDefault();
    event.stopPropagation();
    const next = this.tab() === 'geral' ? 'mesa' : 'geral';
    this.tab.set(next);
    (event.currentTarget as HTMLElement).parentElement?.querySelector<HTMLElement>(`[data-tab="${next}"]`)?.focus();
  }

  submit(event: Event): void {
    event.preventDefault();
    const text = this.draft().trim();
    if (!text) return;
    if (this.onGeneral()) this.sendGeneral.emit(text.slice(0, CHAT_MAX));
    else this.send.emit(text.slice(0, CHAT_MAX));
    this.draft.set('');
  }

  time(iso: string): string {
    const d = new Date(iso);
    return `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
  }

  color(userId: string): string {
    const fixed = this.nameColors().get(userId);
    if (fixed) return fixed;
    if (userId === this.myId()) return '#7fa7e8';
    let hash = 0;
    for (const c of userId) hash = (hash * 31 + c.charCodeAt(0)) >>> 0;
    return NAME_COLORS[hash % NAME_COLORS.length];
  }
}
