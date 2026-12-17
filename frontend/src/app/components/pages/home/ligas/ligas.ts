import { Component, DestroyRef, OnInit, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { RouterLink } from '@angular/router';
import { LeagueApi } from '../../../../core/api/league-api';
import { toApiError } from '../../../../core/api/api-error';
import { GlobalRankingDto, LeagueZone, MyLeagueDto } from '../../../../core/api/league.models';

type LigasTab = 'grupo' | 'cristal';

const ZONE_LABEL: Record<LeagueZone, string> = {
  Promotion: 'Sobe',
  Stay: 'Fica',
  Relegation: 'Desce'
};

/**
 * Tela de ligas (seção 5.4): a semana do jogador, o progresso até entrar num grupo (5 partidas),
 * as 20 partidas que somam bits e o ranking do grupo com as zonas; na aba Cristal, o top global.
 */
@Component({
  selector: 'app-ligas',
  standalone: true,
  imports: [RouterLink],
  host: { id: 'ligas' },
  templateUrl: './ligas.html',
  styleUrl: './ligas.css'
})
export class Ligas implements OnInit {
  private readonly api = inject(LeagueApi);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly destroyRef = inject(DestroyRef);

  readonly tab = signal<LigasTab>('grupo');
  readonly mine = signal<MyLeagueDto | null>(null);
  readonly global = signal<GlobalRankingDto | null>(null);
  readonly error = signal<string | null>(null);
  private readonly now = signal(Date.now());

  readonly zoneLabel = ZONE_LABEL;

  readonly leagueTitle = computed(() => {
    const mine = this.mine();
    if (!mine?.league) return 'Sem liga';
    return mine.league === 'Cristal' ? 'Cristal' : `${mine.league} ${mine.division}`;
  });

  readonly usesBits = computed(() => this.mine()?.metric === 'Bits');

  readonly matchesToJoin = computed(() => {
    const mine = this.mine();
    return mine ? Math.max(0, mine.minimumMatches - mine.matchesPlayed) : 0;
  });

  readonly countedPercent = computed(() => {
    const mine = this.mine();
    return mine ? Math.min(100, (mine.matchesCounted / mine.matchesCountedLimit) * 100) : 0;
  });

  /** "2 dias e 5 h" até domingo 0h (São Paulo), atualizado a cada minuto. */
  readonly timeLeft = computed(() => {
    const mine = this.mine();
    if (!mine) return '';
    const ms = Math.max(0, new Date(mine.weekEndsAt).getTime() - this.now());
    const totalMinutes = Math.floor(ms / 60_000);
    const days = Math.floor(totalMinutes / 1440);
    const hours = Math.floor((totalMinutes % 1440) / 60);
    const minutes = totalMinutes % 60;
    if (days > 0) return `${days} ${days === 1 ? 'dia' : 'dias'} e ${hours} h`;
    if (hours > 0) return `${hours} h e ${minutes} min`;
    return `${minutes} min`;
  });

  ngOnInit(): void {
    this.loadMine();
    if (this.isBrowser) {
      const timer = setInterval(() => this.now.set(Date.now()), 60_000);
      this.destroyRef.onDestroy(() => clearInterval(timer));
    }
  }

  selectTab(tab: LigasTab): void {
    this.tab.set(tab);
    if (tab === 'cristal' && !this.global()) {
      this.api.global().subscribe({
        next: global => this.global.set(global),
        error: error => this.error.set(toApiError(error).message)
      });
    }
  }

  formatBits(bits: number): string {
    return bits.toLocaleString('pt-BR', { maximumFractionDigits: 1 });
  }

  private loadMine(): void {
    this.api.myGroup().subscribe({
      next: mine => this.mine.set(mine),
      error: error => this.error.set(toApiError(error).message)
    });
  }
}
