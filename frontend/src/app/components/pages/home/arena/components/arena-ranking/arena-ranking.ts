import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { LeagueApi } from '../../../../../../core/api/league-api';
import { GlobalRankingDto, MyLeagueDto } from '../../../../../../core/api/league.models';
import { toApiError } from '../../../../../../core/api/api-error';
import { rankingItems } from '../../arena.logic';

// Aba Ranking da Arena: o grupo da semana com as zonas (ou o top 100 global no Cristal).
@Component({
  selector: 'app-arena-ranking',
  standalone: true,
  templateUrl: './arena-ranking.html',
  styleUrl: './arena-ranking.css'
})
export class ArenaRanking implements OnInit {
  private readonly api = inject(LeagueApi);

  readonly league = signal<MyLeagueDto | null>(null);
  readonly global = signal<GlobalRankingDto | null>(null);
  readonly error = signal<string | null>(null);

  readonly crystal = computed(() => this.league()?.league === 'Cristal');
  readonly items = computed(() => {
    const league = this.league();
    return league && league.inGroup ? rankingItems(league) : [];
  });

  ngOnInit(): void {
    this.api.myGroup().subscribe({
      next: league => {
        this.league.set(league);
        if (league.league === 'Cristal') {
          this.api.global().subscribe({ next: g => this.global.set(g), error: err => this.error.set(toApiError(err).message) });
        }
      },
      error: err => this.error.set(toApiError(err).message)
    });
  }
}
