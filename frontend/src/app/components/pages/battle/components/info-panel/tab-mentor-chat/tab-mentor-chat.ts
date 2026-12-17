import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BattleStateService } from '../../../../../../services/battle-state';
import { WalletService } from '../../../../../../services/wallet';

/**
 * Painel do mestre: as 3 dicas pré-definidas da quest, pagas em ouro (seção 3.2). O chat com
 * perguntas prontas sobre o código (seção 7.4) chega numa fase posterior.
 */
@Component({
  selector: 'app-tab-mentor-chat',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './tab-mentor-chat.html',
  styleUrl: './tab-mentor-chat.css'
})
export class TabMentorChat {
  battleState = inject(BattleStateService);
  readonly wallet = inject(WalletService);
  draft = signal('');

  sendMessage(): void {
    const text = this.draft().trim();
    if (!text) {
      return;
    }
    const timestamp = new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
    this.battleState.addChatMessage({ id: crypto.randomUUID(), sender: 'user', text, timestamp });
    this.battleState.addChatMessage({
      id: crypto.randomUUID(),
      sender: 'mentor',
      text: 'Ainda não sei responder perguntas livres. Por enquanto, posso ajudar com as dicas abaixo.',
      timestamp
    });
    this.draft.set('');
  }

  /** A próxima dica que pode ser comprada (elas abrem na ordem). */
  nextHintOrder(): number {
    return this.battleState.hints().filter(h => h.unlocked).length + 1;
  }

  buyHint(order: number): void {
    this.battleState.unlockHint(order);
  }
}
