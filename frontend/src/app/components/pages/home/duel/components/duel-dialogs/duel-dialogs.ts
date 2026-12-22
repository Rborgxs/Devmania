import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DuelSession } from '../../../../../../services/duel-session';
import { REPORT_REASONS, ReportReason } from '../../../../../../core/api/duel.models';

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
  readonly skipOpen = input(false);
  readonly forfeitClosed = output<void>();
  readonly reportClosed = output<void>();
  readonly skipClosed = output<void>();

  readonly reasons = REPORT_REASONS;
  readonly reason = signal<ReportReason | null>(null);
  readonly comment = signal('');
  readonly sending = signal(false);

  readonly skipSeconds = computed(() => Math.ceil((this.session.skipLeftMs() ?? 0) / 1000));

  readonly forfeitText = computed(() => {
    if (this.session.isPlacement()) {
      return 'A colocação termina agora, com os pontos dos desafios que você já resolveu.';
    }
    return this.session.round() <= 1
      ? 'Na 1ª rodada você sai sem perder rating, mas também sem ouro. O adversário fica com a vitória.'
      : 'A partida já passou da 1ª rodada: desistir conta como derrota, com perda de rating.';
  });

  confirmSkip(): void {
    void this.session.requestSkip();
    this.skipClosed.emit();
  }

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
