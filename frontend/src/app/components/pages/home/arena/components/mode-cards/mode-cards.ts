import { Component, computed, inject, input, output } from '@angular/core';
import { GameMode } from '../../../../../../core/api/duel.models';
import { GameModeName } from '../../../../../../core/api/api.models';
import { TournamentStore } from '../../../../../../services/tournament-store';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { MODE_UNLOCK } from '../../../../../../shared/social/social-format';
import { MODE_CARDS, TOURNAMENT_COLOR } from '../../arena.logic';
import { ModeBanner } from '../mode-banner/mode-banner';

// Faixa de baixo da Arena: os três modos (com Jogar) e o card do Torneio da semana.
@Component({
  selector: 'app-mode-cards',
  standalone: true,
  imports: [PxIcon, ModeBanner],
  templateUrl: './mode-cards.html',
  styleUrl: './mode-cards.css'
})
export class ModeCards {
  readonly unlocked = input<GameModeName[]>(['Fit']);
  readonly play = output<GameMode>();
  readonly openTournament = output<void>();

  readonly store = inject(TournamentStore);
  readonly tournamentColor = TOURNAMENT_COLOR;
  readonly unlockAt = MODE_UNLOCK;

  readonly cards = computed(() => MODE_CARDS.map(c => ({ ...c, locked: !this.unlocked().includes(c.mode) })));

  tournamentAction(): void {
    if (this.store.state() === 'ready' && !this.store.iAmReady()) this.store.ready();
    else this.openTournament.emit();
  }
}
