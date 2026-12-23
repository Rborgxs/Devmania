import { Component, input, output } from '@angular/core';
import { League } from '../../../../../../core/api/api.models';
import { PxDialog } from '../../../../../../shared/px-dialog/px-dialog';
import { leagueLabel } from '../../../../../../shared/league-label';
import { LEAGUE_INFO } from '../../arena.logic';

// Pop-up "Ligas": as 7 ligas em ordem, o que cada uma libera, como o ranking conta e quantos sobem e caem por semana.
@Component({
  selector: 'app-leagues-dialog',
  standalone: true,
  imports: [PxDialog],
  templateUrl: './leagues-dialog.html',
  styleUrl: './leagues-dialog.css'
})
export class LeaguesDialog {
  readonly current = input<League | null>(null);
  readonly division = input<number | null>(null);
  readonly colors = input.required<Record<League, string>>();
  readonly closed = output<void>();

  readonly leagues = LEAGUE_INFO;

  here(league: League): string | null {
    return league === this.current() ? leagueLabel(league, this.division()) : null;
  }

  zones(promotion: number, relegation: number, league: League): string {
    if (league === 'Cristal') return 'Ranking global dos 100 melhores';
    const up = promotion > 0 ? `Sobem ${promotion}` : '';
    const down = relegation > 0 ? `caem ${relegation}` : 'ninguém cai';
    return `${up}${up ? ' · ' : ''}${down} (grupo de 30)`;
  }
}
