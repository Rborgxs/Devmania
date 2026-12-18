import { Component, inject, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../../../services/auth';

@Component({
  selector: 'app-arena-profile-block',
  standalone: true,
  imports: [RouterLink],
  host: { id: 'arena-profile-block' },
  templateUrl: './arena-profile-block.html',
  styleUrl: './arena-profile-block.css'
})
export class ArenaProfileBlock {
  private readonly auth = inject(AuthService);

  readonly displayName = computed(() => this.auth.player()?.displayName ?? 'Aventureiro');

  readonly hasLeague = computed(() => {
    const league = this.auth.player()?.league;
    return !!league?.placementDone && !!league.league;
  });

  readonly leagueLabel = computed(() => {
    const league = this.auth.player()?.league;
    if (!league?.placementDone || !league.league) {
      return 'Sem liga: faça a colocação';
    }
    return league.league === 'Cristal' ? 'Cristal' : `${league.league} ${league.division}`;
  });

  readonly fitRating = computed(() => {
    const player = this.auth.player();
    return player?.league.ratingVisible ? player.ratings.fit : null;
  });
}
