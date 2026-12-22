import { Component, computed, inject } from '@angular/core';
import { DuelPlayerDto } from '../../../../../../core/api/duel.models';
import { DuelSession } from '../../../../../../services/duel-session';
import { SheetPreview } from '../../../../../../shared/sheet-preview/sheet-preview';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { formatClock } from '../../duel-format';

const BUBBLE_MS = 5000;

// Placar: você à esquerda (azul), o cronômetro da rodada no centro e o oponente à direita (vermelho).
@Component({
  selector: 'app-duel-header',
  standalone: true,
  imports: [SheetPreview, PxIcon],
  host: { id: 'duel-header' },
  templateUrl: './duel-header.html',
  styleUrl: './duel-header.css'
})
export class DuelHeader {
  readonly session = inject(DuelSession);

  readonly clock = computed(() => formatClock(this.session.remainingMs()));
  // No último minuto o cronômetro fica vermelho e pisca de leve.
  readonly urgent = computed(() => {
    const left = this.session.remainingMs();
    return left !== null && left <= 60_000 && !this.session.finished();
  });
  readonly pips = computed(() => Array.from({ length: this.session.isPlacement() ? 3 : 2 }, (_, i) => i));

  // A última fala do oponente aparece como balão por alguns segundos.
  readonly bubble = computed(() => {
    const opponent = this.session.opponent();
    if (!opponent) return null;
    const last = [...this.session.chat()].reverse().find(m => m.fromUserId === opponent.userId);
    if (!last) return null;
    return this.session.serverNowMs() - Date.parse(last.at) < BUBBLE_MS ? last.text : null;
  });

  hasSkin(player: DuelPlayerDto | null): boolean {
    return !!player?.skin && player.skin !== 'silhueta';
  }

  leagueLabel(player: DuelPlayerDto): string {
    if (player.isBot) return 'BOT';
    return player.league ? player.league.toUpperCase() : '';
  }
}
