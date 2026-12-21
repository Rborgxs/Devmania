import { Component, ElementRef, effect, input, output, signal, viewChild } from '@angular/core';
import { ChatLine } from '../../core/api/world.models';

// Lista de mensagens com o campo de envio: usada na Taberna e no chat do clã.
@Component({
  selector: 'app-chat-log',
  standalone: true,
  template: `
    <div class="chat">
      <ol class="chat__lines" #list aria-live="polite">
        @for (line of lines(); track line.id) {
          <li class="chat__line" [class.chat__line--mine]="line.userId === myId()">
            <span class="chat__name">{{ line.displayName }}</span>
            <span class="chat__text">{{ line.text }}</span>
            <time class="chat__time">{{ time(line.createdAt) }}</time>
          </li>
        } @empty {
          <li class="chat__empty">Ninguém falou ainda. Comece a conversa!</li>
        }
      </ol>
      <form class="chat__form" (submit)="submit($event)">
        <input class="chat__input" type="text" maxlength="200" placeholder="Escreva uma mensagem…" aria-label="Mensagem"
          [value]="draft()" (input)="draft.set($any($event.target).value)" (keydown)="$event.stopPropagation()">
        <button class="chat__send" type="submit" [disabled]="!draft().trim() || disabled()">Enviar</button>
      </form>
    </div>
  `,
  styles: `
    .chat { display: grid; gap: 0.5rem; }
    .chat__lines { list-style: none; margin: 0; padding: 0.5rem; height: 240px; overflow-y: auto; background: var(--color-black); display: grid; align-content: start; gap: 0.3rem; font-size: 0.85rem; }
    .chat__line { display: flex; gap: 0.4rem; align-items: baseline; }
    .chat__line--mine .chat__name { color: var(--color-success); }
    .chat__name { color: var(--color-yellow-primary); white-space: nowrap; }
    .chat__text { flex: 1; color: var(--color-yellow-secundary); word-break: break-word; }
    .chat__time { color: var(--color-gray); font-size: 0.7rem; }
    .chat__empty { color: var(--color-gray); }
    .chat__form { display: flex; gap: 0.4rem; }
    .chat__input { flex: 1; font-family: var(--fonte-std); background: var(--color-black); color: var(--color-yellow-secundary); border: 1px solid var(--color-brown-second); padding: 0.4rem; }
    .chat__send { font-family: var(--fonte-std); background: var(--color-yellow-primary); color: var(--color-brown-primary); border: none; padding: 0 0.8rem; cursor: pointer; }
    .chat__send:disabled { opacity: 0.5; cursor: default; }
  `
})
export class ChatLog {
  readonly lines = input.required<ChatLine[]>();
  readonly myId = input<string | null>(null);
  readonly disabled = input(false);
  readonly send = output<string>();

  readonly draft = signal('');
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  constructor() {
    // Sempre na última mensagem.
    effect(() => {
      this.lines();
      const el = this.list()?.nativeElement;
      if (el) queueMicrotask(() => (el.scrollTop = el.scrollHeight));
    });
  }

  submit(event: Event): void {
    event.preventDefault();
    const text = this.draft().trim();
    if (!text) return;
    this.send.emit(text);
    this.draft.set('');
  }

  time(iso: string): string {
    return new Date(iso).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  }
}
