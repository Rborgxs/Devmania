import { Component, inject, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EloService } from '../../../../../../services/elo';
import { ArenaStateService } from '../../../../../../services/arena-state';
import { AuthService } from '../../../../../../services/auth';
import { EloProgressBar } from '../elo-progress-bar/elo-progress-bar';

@Component({
  selector: 'app-arena-profile-block',
  standalone: true,
  imports: [EloProgressBar, RouterLink],
  host: { id: 'arena-profile-block' },
  templateUrl: './arena-profile-block.html',
  styleUrl: './arena-profile-block.css'
})
export class ArenaProfileBlock {
  private readonly eloService = inject(EloService);
  private readonly arenaState = inject(ArenaStateService);
  private readonly auth = inject(AuthService);

  readonly displayName = computed(() => this.auth.player()?.displayName ?? 'Aventureiro');

  /** Já fez a colocação: o ranking da semana (tela de Ligas) passa a fazer sentido. */
  readonly hasLeague = computed(() => {
    const league = this.auth.player()?.league;
    return !!league?.placementDone && !!league.league;
  });

  /** Liga e divisão reais. Antes da colocação o jogador ainda não tem liga (seção 5.2). */
  readonly leagueLabel = computed(() => {
    const league = this.auth.player()?.league;
    if (!league?.placementDone || !league.league) {
      return 'Sem liga: faça a colocação';
    }
    return league.league === 'Cristal' ? 'Cristal' : `${league.league} ${league.division}`;
  });

  /** Rating do Fit, só nas ligas em que ele é visível (Safira em diante). */
  readonly fitRating = computed(() => {
    const player = this.auth.player();
    return player?.league.ratingVisible ? player.ratings.fit : null;
  });

  selectedMode = this.arenaState.selectedMode;

  progress = computed(() => this.eloService.getProgress(this.selectedMode()));

  modeLabel = computed(() => {
    const labels = { feat: 'Feat', fix: 'Fix', style: 'Style' } as const;
    return labels[this.selectedMode()];
  });
}
