import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DuelSession } from '../../../../../../services/duel-session';
import { REPORT_REASONS, ReportReason } from '../../../../../../core/api/duel.models';

/**
 * Diálogos do duelo: resposta ao pedido de pulo do adversário (aparece sozinho), confirmação de
 * desistência e denúncia.
 */
@Component({
  selector: 'app-duel-dialogs',
  standalone: true,
  imports: [FormsModule],
  host: { id: 'duel-dialogs' },
  templateUrl: './duel-dialogs.html',
  styleUrl: './duel-dialogs.css'
})
export class DuelDialogs {
  readonly session = inject(DuelSession);

  readonly forfeitOpen = input(false);
  readonly reportOpen = input(false);
  readonly forfeitClosed = output<void>();
  readonly reportClosed = output<void>();

  readonly reasons = REPORT_REASONS;
  readonly reason = signal<ReportReason | null>(null);
  readonly comment = signal('');
  readonly sending = signal(false);

  readonly skipSeconds = computed(() => Math.ceil((this.session.skipLeftMs() ?? 0) / 1000));

  /** Seção 4.5 e Apêndice A.6: na 1ª rodada quem sai não perde rating; depois conta como derrota. */
  readonly forfeitText = computed(() => {
    if (this.session.isPlacement()) {
      return 'A colocação termina agora, com os pontos dos desafios que você já resolveu.';
    }
    return this.session.round() <= 1
      ? 'Na 1ª rodada você sai sem perder rating, mas também sem ouro. O adversário fica com a vitória.'
      : 'A partida já passou da 1ª rodada: desistir conta como derrota, com perda de rating.';
  });

  answerSkip(accept: boolean): void {
    void this.session.answerSkip(accept);
  }

  confirmForfeit(): void {
    void this.session.forfeit();
    this.forfeitClosed.emit();
  }

  async sendReport(): Promise<void> {
    const reason = this.reason();
    if (!reason || this.sending()) return;
    this.sending.set(true);
    const ok = await this.session.report(reason, this.comment().trim() || null);
    this.sending.set(false);
    if (ok) {
      this.reason.set(null);
      this.comment.set('');
      this.reportClosed.emit();
    }
  }
}
