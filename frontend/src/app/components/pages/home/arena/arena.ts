import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ArenaSidebar } from './components/arena-sidebar/arena-sidebar';
import { ChestPanel } from './components/chest-panel/chest-panel';
import { ModeSelector } from './components/mode-selector/mode-selector';
import { ArenaProfileBlock } from './components/arena-profile-block/arena-profile-block';
import { DuelModeModal, DuelQueueType } from './components/duel-mode-modal/duel-mode-modal';
import { DuelSearchModal } from './components/duel-search-modal/duel-search-modal';
import { AuthService } from '../../../../services/auth';
import { BattleMode } from '../../../../models/elo';
import { GameMode } from '../../../../core/api/duel.models';

/** Modo da tela (rótulos antigos do front) para o modo da API. */
const API_MODE: Record<BattleMode, GameMode> = { feat: 'Fit', fix: 'Fix', style: 'Style' };

@Component({
  selector: 'app-arena',
  standalone: true,
  imports: [ArenaSidebar, ChestPanel, ModeSelector, ArenaProfileBlock, DuelModeModal, DuelSearchModal],
  host: { id: 'arena' },
  templateUrl: './arena.html',
  styleUrl: './arena.css'
})
export class Arena {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  isModeModalOpen = signal(false);
  isSearching = signal(false);
  pendingMode = signal<BattleMode>('feat');

  /** Enquanto o perfil não carregou, assume que a colocação foi feita (o servidor confere de novo). */
  readonly placementDone = computed(() => this.auth.player()?.league.placementDone ?? true);
  readonly apiMode = computed(() => API_MODE[this.pendingMode()]);

  onDuelRequested(mode: BattleMode): void {
    if (!this.placementDone()) {
      void this.router.navigateByUrl('/colocacao');
      return;
    }
    this.pendingMode.set(mode);
    this.isModeModalOpen.set(true);
  }

  closeModeModal(): void {
    this.isModeModalOpen.set(false);
  }

  onQueueTypeSelected(queueType: DuelQueueType): void {
    this.isModeModalOpen.set(false);
    if (queueType === 'ranqueado') {
      this.isSearching.set(true);
    }
  }

  cancelSearch(): void {
    this.isSearching.set(false);
  }
}
