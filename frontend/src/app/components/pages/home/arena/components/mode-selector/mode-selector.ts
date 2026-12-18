import { Component, signal, output, inject, input, computed } from '@angular/core';
import { BattleMode } from '../../../../../../models/elo';
import { ArenaStateService } from '../../../../../../services/arena-state';
import { AuthService } from '../../../../../../services/auth';

/** Nome do modo na API e liga em que ele é liberado (seção 5.1). */
const MODE_RULES: Record<BattleMode, { api: 'Fit' | 'Fix' | 'Style'; unlocksAt: string; implemented: boolean }> = {
  feat: { api: 'Fit', unlocksAt: 'Madeira', implemented: true },
  fix: { api: 'Fix', unlocksAt: 'Safira', implemented: true },
  // O Style entra na etapa 5b.
  style: { api: 'Style', unlocksAt: 'Rubi', implemented: false }
};

interface ModeOption {
  id: BattleMode;
  label: string;
  icon: string;
  description: string;
  available: boolean;
  /** Por que o modo está bloqueado ("Em breve", "Desde Safira"). */
  lockLabel: string | null;
}

@Component({
  selector: 'app-mode-selector',
  standalone: true,
  imports: [],
  host: { id: 'mode-selector' },
  templateUrl: './mode-selector.html',
  styleUrl: './mode-selector.css'
})
export class ModeSelector {
  private readonly arenaState = inject(ArenaStateService);
  private readonly auth = inject(AuthService);

  /** Sem colocação, o botão leva aos 3 desafios em vez da fila. */
  placementDone = input(true);

  modeSelected = output<BattleMode>();
  duelRequested = output<BattleMode>();

  selectedMode = this.arenaState.selectedMode;
  hoveredTooltip = signal<BattleMode | null>(null);

  /** Modos liberados pela liga do jogador (vêm do /players/me). Antes da colocação, só o Fit. */
  private readonly unlocked = computed(() => this.auth.player()?.league.unlockedModes ?? ['Fit']);

  readonly modes = computed<ModeOption[]>(() => {
    const unlocked = this.unlocked();
    const option = (id: BattleMode, label: string, icon: string, description: string): ModeOption => {
      const rule = MODE_RULES[id];
      const open = rule.implemented && (id === 'feat' || unlocked.includes(rule.api));
      const lockLabel = !rule.implemented ? 'Em breve' : open ? null : `Desde ${rule.unlocksAt}`;
      return { id, label, icon, description, available: open, lockLabel };
    };
    return [
      option('feat', 'Feat', '/assets/icons/feat_logo.png', 'Crie funções, classes e funcionalidades do zero'),
      option('fix', 'Fix', '/assets/icons/fix_logo.png', 'Debugue códigos e encontre bugs'),
      option('style', 'Style', '/assets/icons/style_logo.png', 'Centralize divs e mexa com estilização')
    ];
  });

  readonly selectedAvailable = computed(() => this.modes().find(m => m.id === this.selectedMode())?.available ?? false);

  selectMode(mode: BattleMode): void {
    if (!this.modes().find(m => m.id === mode)?.available) {
      return;
    }
    this.arenaState.setMode(mode);
    this.modeSelected.emit(mode);
  }

  showTooltip(mode: BattleMode): void {
    this.hoveredTooltip.set(mode);
  }

  hideTooltip(): void {
    this.hoveredTooltip.set(null);
  }

  requestDuel(): void {
    this.duelRequested.emit(this.selectedMode());
  }
}
