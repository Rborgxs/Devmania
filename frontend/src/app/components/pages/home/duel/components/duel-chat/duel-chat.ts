import { Component, ElementRef, computed, effect, inject, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DuelSession, MAX_CHAT_LENGTH } from '../../../../../../services/duel-session';
import { SfxDirective } from '../../../../../../shared/sfx/sfx.directive';

export const DUEL_EMOJIS = ['👍', '👏', '😄', '😅', '😮', '😤', '🔥', '⚔️', '🛡️', '🧠', '🤝', 'GG'];

@Component({
  selector: 'app-duel-chat',
  standalone: true,
  imports: [FormsModule, SfxDirective],
  host: { id: 'duel-chat' },
  templateUrl: './duel-chat.html',
  styleUrl: './duel-chat.css'
})
export class DuelChat {
  readonly session = inject(DuelSession);
  readonly reportRequested = output<void>();

  readonly emojis = DUEL_EMOJIS;
  readonly maxLength = MAX_CHAT_LENGTH;

  readonly text = signal('');
  readonly sending = signal(false);
  readonly showEmojis = signal(false);

  readonly canReport = computed(() => {
    const opponent = this.session.opponent();
    return opponent !== null && !opponent.isBot;
  });

  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  constructor() {
    // Rola para a última mensagem.
    effect(() => {
      this.session.chat().length;
      queueMicrotask(() => {
        const element = this.list()?.nativeElement;
        if (element) element.scrollTop = element.scrollHeight;
      });
    });
  }

  isMine(fromUserId: string): boolean {
    return fromUserId === this.session.you();
  }

  addEmoji(emoji: string): void {
    const next = `${this.text()}${this.text() && !this.text().endsWith(' ') ? ' ' : ''}${emoji}`;
    if (next.length <= this.maxLength) this.text.set(next);
  }

  sendEmoji(emoji: string): void {
    this.showEmojis.set(false);
    void this.session.sendChat(emoji);
  }

  async send(): Promise<void> {
    const text = this.text().trim();
    if (!text || this.sending()) return;
    this.sending.set(true);
    const ok = await this.session.sendChat(text);
    this.sending.set(false);
    if (ok) this.text.set('');
  }

  time(at: string): string {
    return new Date(at).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  }
}
