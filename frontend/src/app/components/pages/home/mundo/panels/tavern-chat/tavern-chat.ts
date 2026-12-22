import { Component, ElementRef, effect, input, output, signal, viewChild } from '@angular/core';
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
  readonly placeholder = input<string | null>(null);
  readonly inputLabel = input('Mensagem para a mesa');
  // Guilda: cor e selo de cargo por jogador.
  readonly nameColors = input<ReadonlyMap<string, string>>(new Map());
  readonly badges = input<ReadonlyMap<string, string>>(new Map());
  readonly send = output<string>();

  readonly draft = signal('');
  readonly max = CHAT_MAX;
  readonly history = CHAT_HISTORY;
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  constructor() {
    effect(() => {
      this.feed();
      const el = this.list()?.nativeElement;
      if (el) queueMicrotask(() => (el.scrollTop = el.scrollHeight));
    });
  }

  submit(event: Event): void {
    event.preventDefault();
    const text = this.draft().trim();
    if (!text) return;
    this.send.emit(text.slice(0, CHAT_MAX));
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
