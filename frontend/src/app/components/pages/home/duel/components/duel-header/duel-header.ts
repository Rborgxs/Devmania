import { Component, computed, inject } from '@angular/core';
import { DuelPlayerDto } from '../../../../../../core/api/duel.models';
import { DuelSession } from '../../../../../../services/duel-session';
import { avatarSrc, difficultyLabel, formatClock } from '../../duel-format';

@Component({
  selector: 'app-duel-header',
  standalone: true,
  imports: [],
  host: { id: 'duel-header' },
  templateUrl: './duel-header.html',
  styleUrl: './duel-header.css'
})
export class DuelHeader {
  readonly session = inject(DuelSession);

  readonly clock = computed(() => formatClock(this.session.remainingMs()));
  readonly urgent = computed(() => (this.session.remainingMs() ?? Infinity) <= 60_000);
  readonly difficulty = computed(() => difficultyLabel(this.session.problem()?.difficulty));
  readonly pips = computed(() => Array.from({ length: this.session.isPlacement() ? 3 : 2 }, (_, i) => i));

  readonly avatarSrc = avatarSrc;

  subtitle(player: DuelPlayerDto): string {
    if (player.isBot) return 'Bot de treino';
    if (!player.connected) return 'Desconectado';
    return this.session.kind() !== 'Placement' ? `${player.skipsLeft} ${player.skipsLeft === 1 ? 'pulo' : 'pulos'}` : '';
  }
}
