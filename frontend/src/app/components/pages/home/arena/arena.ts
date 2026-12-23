import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DuelSearchModal } from './components/duel-search-modal/duel-search-modal';
import { ArenaRanking } from './components/arena-ranking/arena-ranking';
import { ModeCards } from './components/mode-cards/mode-cards';
import { TournamentDialog } from './components/tournament-dialog/tournament-dialog';
import { FriendsPanel } from '../../../../shared/social/friends-panel/friends-panel';
import { AuthService } from '../../../../services/auth';
import { TournamentStore } from '../../../../services/tournament-store';
import { GameMode } from '../../../../core/api/duel.models';
import { GameModeName, League } from '../../../../core/api/api.models';
import { leagueLabel } from '../../../../shared/league-label';
import { MODE_COLOR, MODE_UNLOCK, modeLabel } from '../../../../shared/social/social-format';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { LeaguesDialog } from './components/leagues-dialog/leagues-dialog';

export type ArenaTab = 'ranking' | 'friends';

const RATING_MAX = 1100;

// Cor de cada liga (a insígnia é um brasão em CSS: o projeto não tem arte de liga).
export const LEAGUE_COLOR: Record<League, string> = {
  Madeira: '#8a5a2b',
  Pedra: '#8c9198',
  Safira: '#3f6fd0',
  Rubi: '#c23b4a',
  Ametista: '#8f5ad0',
  Diamante: '#5fc8d8',
  Cristal: '#cfe8f3'
};

// Arena: rating, liga atual, Ranking/Amigos e os cards de modo e do Torneio.
@Component({
  selector: 'app-arena',
  standalone: true,
  imports: [DuelSearchModal, ArenaRanking, ModeCards, TournamentDialog, FriendsPanel, SheetPreview, LeaguesDialog, PxIcon],
  providers: [TournamentStore],
  host: { id: 'arena' },
  templateUrl: './arena.html',
  styleUrl: './arena.css'
})
export class Arena implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly tournament = inject(TournamentStore);

  readonly tab = signal<ArenaTab>('ranking');
  readonly isSearching = signal(false);
  readonly tournamentOpen = signal(false);
  readonly leaguesOpen = signal(false);
  readonly leagueColors = LEAGUE_COLOR;
  readonly apiMode = signal<GameMode>('Fit');

  readonly player = this.auth.player;
  readonly skin = computed(() => this.player()?.skin ?? null);
  readonly heroHeight = 140;
  readonly placementDone = computed(() => this.player()?.league.placementDone ?? true);
  readonly unlocked = computed<GameModeName[]>(() => this.player()?.league.unlockedModes ?? ['Fit']);
  readonly league = computed(() => this.player()?.league.league ?? null);
  readonly leagueName = computed(() => {
    const l = this.player()?.league;
    return l?.league ? leagueLabel(l.league, l.division) : 'Sem liga';
  });
  readonly crestColor = computed(() => (this.league() ? LEAGUE_COLOR[this.league()!] : '#5c4330'));

  readonly overall = computed(() => {
    const value = this.player()?.ratings.overall;
    return value === null || value === undefined ? null : Math.round(value);
  });

  readonly modes = computed(() => {
    const r = this.player()?.ratings;
    return (['Fit', 'Fix', 'Style'] as GameMode[]).map(mode => ({
      mode,
      label: modeLabel(mode),
      value: r ? (mode === 'Fit' ? r.fit : mode === 'Fix' ? r.fix : r.style) : null,
      locked: !this.unlocked().includes(mode),
      color: MODE_COLOR[mode],
      unlockAt: MODE_UNLOCK[mode]
    }));
  });

  readonly overallColor = MODE_COLOR.Overall;

  ngOnInit(): void {
    this.tournament.start();
  }

  width(value: number | null): number {
    return value === null ? 0 : Math.max(0, Math.min(100, (value / RATING_MAX) * 100));
  }

  selectTab(tab: ArenaTab): void {
    this.tab.set(tab);
  }

  onTabKey(event: KeyboardEvent): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    event.preventDefault();
    const next: ArenaTab = this.tab() === 'ranking' ? 'friends' : 'ranking';
    this.tab.set(next);
    (event.currentTarget as HTMLElement).parentElement?.querySelector<HTMLElement>(`[data-tab="${next}"]`)?.focus();
  }

  play(mode: GameMode): void {
    if (!this.placementDone()) {
      void this.router.navigateByUrl('/colocacao');
      return;
    }
    // Só existe a fila ranqueada: Jogar vai direto para a busca de adversário.
    this.apiMode.set(mode);
    this.isSearching.set(true);
  }
}
