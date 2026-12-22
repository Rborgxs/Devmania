import { Component, inject, signal } from '@angular/core';
import { MentorApi } from '../../../../../../core/api/mentor-api';
import { MENTOR_QUESTIONS, MentorQuestion } from '../../../../../../core/api/mentor.models';
import { toApiError } from '../../../../../../core/api/api-error';
import { BattleStateService } from '../../../../../../services/battle-state';
import { WalletService } from '../../../../../../services/wallet';
import { PriceShortfall, shortfallTitle } from '../../../../../../shared/price/price';

@Component({
  selector: 'app-tab-mentor-chat',
  standalone: true,
  imports: [PriceShortfall],
  templateUrl: './tab-mentor-chat.html',
  styleUrl: './tab-mentor-chat.css'
})
export class TabMentorChat {
  battleState = inject(BattleStateService);
  readonly wallet = inject(WalletService);
  private readonly mentor = inject(MentorApi);

  readonly questions = MENTOR_QUESTIONS;
  readonly asking = signal(false);
  // Confirmar o preço antes de cobrar a dica.
  readonly confirming = signal<number | null>(null);

  shortfall(price: number): string {
    return shortfallTitle(price, this.wallet.coins());
  }

  // Chat sem IA: o jogador escolhe uma pergunta pronta e o servidor responde pelo último envio.
  ask(question: MentorQuestion, label: string): void {
    if (this.asking()) {
      return;
    }
    this.say('user', label);
    this.asking.set(true);
    const problemId = this.battleState.trainingProblemId();
    const ref = problemId !== null ? { trainingProblemId: problemId } : { questId: this.battleState.quest()?.id };
    this.mentor.ask(question, ref).subscribe({
      next: answer => {
        this.say('mentor', answer.text);
        this.asking.set(false);
      },
      error: err => {
        this.say('mentor', toApiError(err).message);
        this.asking.set(false);
      }
    });
  }

  nextHintOrder(): number {
    return this.battleState.hints().filter(h => h.unlocked).length + 1;
  }

  buyHint(order: number): void {
    this.battleState.unlockHint(order);
  }

  confirmHint(order: number): void {
    this.confirming.set(null);
    this.battleState.unlockHint(order);
  }

  private say(sender: 'user' | 'mentor', text: string): void {
    const timestamp = new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
    this.battleState.addChatMessage({ id: crypto.randomUUID(), sender, text, timestamp });
  }
}
