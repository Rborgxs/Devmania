import { Component, computed, inject } from '@angular/core';
import { DuelPlayerDto } from '../../../../../../core/api/duel.models';
import { DuelSession } from '../../../../../../services/duel-session';
import { avatarSrc, difficultyLabel, formatClock } from '../../duel-format';

/** Topo do duelo: os dois jogadores, o placar da melhor de 3, a rodada e o cronômetro do servidor. */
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
  /** Últimos 60 s: o cronômetro fica vermelho. */
  readonly urgent = computed(() => (this.session.remainingMs() ?? Infinity) <= 60_000);
  readonly difficulty = computed(() => difficultyLabel(this.session.problem()?.difficulty));
  /** Na colocação as 3 rodadas são jogadas; no ranqueado vence quem fizer 2. */
  readonly pips = computed(() => Array.from({ length: this.session.isPlacement() ? 3 : 2 }, (_, i) => i));

  readonly avatarSrc = avatarSrc;

  subtitle(player: DuelPlayerDto): string {
    if (player.isBot) return 'Bot de treino';
    if (!player.connected) return 'Desconectado';
    return this.session.kind() === 'Ranked' ? `${player.skipsLeft} ${player.skipsLeft === 1 ? 'pulo' : 'pulos'}` : '';
  }
}
