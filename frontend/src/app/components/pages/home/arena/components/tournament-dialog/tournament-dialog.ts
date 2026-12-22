import { Component, DestroyRef, PLATFORM_ID, computed, inject, output, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { TournamentStore } from '../../../../../../services/tournament-store';
import { TournamentMatch, TournamentPlayer } from '../../../../../../core/api/tournament.models';
import { PxDialog } from '../../../../../../shared/px-dialog/px-dialog';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { modeLabel } from '../../../../../../shared/social/social-format';

// Pop-up do torneio da semana: regras, prêmios, contagem, inscritos, inscrição e a chave (quartas → semi → final).
@Component({
  selector: 'app-tournament-dialog',
  standalone: true,
  imports: [PxDialog, PxIcon],
  templateUrl: './tournament-dialog.html',
  styleUrl: './tournament-dialog.css'
})
export class TournamentDialog {
  readonly modeLabel = modeLabel;
  readonly closed = output<void>();
  readonly store = inject(TournamentStore);
  private readonly now = signal(Date.now());

  readonly t = this.store.current;
  readonly season = computed(() => this.store.board()?.season ?? null);
  readonly prizes = computed(() => {
    const b = this.store.board();
    return b ? [
      { place: '1º', amount: b.firstPrize, tone: 'gold' },
      { place: '2º', amount: b.secondPrize, tone: 'silver' },
      { place: 'Semi', amount: b.semifinalPrize, tone: 'bronze' }
    ] : [];
  });

  readonly countdown = computed(() => {
    const t = this.t();
    if (!t || t.status !== 'Open') return null;
    const ms = Math.max(0, Date.parse(t.registrationClosesAt) - this.now());
    const minutes = Math.floor(ms / 60000);
    const d = Math.floor(minutes / 1440);
    const h = Math.floor((minutes % 1440) / 60);
    const m = minutes % 60;
    return `${String(d).padStart(2, '0')}d ${String(h).padStart(2, '0')}h ${String(m).padStart(2, '0')}m`;
  });

  readonly closesLabel = computed(() => {
    const t = this.t();
    if (!t) return '';
    const d = new Date(t.registrationClosesAt);
    return `Inscrições até ${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')} às ${d.getHours()}h`;
  });

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      const timer = setInterval(() => this.now.set(Date.now()), 30_000);
      inject(DestroyRef).onDestroy(() => clearInterval(timer));
    }
  }

  winner(match: TournamentMatch, player: TournamentPlayer | null): boolean {
    return !!player && match.winnerId === player.userId;
  }
}
