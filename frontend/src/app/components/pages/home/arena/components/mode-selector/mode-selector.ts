import { Component, signal, output, inject, input, computed } from '@angular/core';
import { BattleMode } from '../../../../../../models/elo';
import { ArenaStateService } from '../../../../../../services/arena-state';

interface ModeOption {
  id: BattleMode;
  label: string;
  icon: string;
  description: string;
  /** Fix e Style chegam na fase 5; por enquanto só o Fit (aqui "Feat") tem duelo. */
  available: boolean;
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

  /** Sem colocação, o botão leva aos 3 desafios em vez da fila. */
  placementDone = input(true);

  modeSelected = output<BattleMode>();
  duelRequested = output<BattleMode>();

  selectedMode = this.arenaState.selectedMode;
  hoveredTooltip = signal<BattleMode | null>(null);

  modes: ModeOption[] = [
    {
      id: 'feat',
      label: 'Feat',
      icon: '/assets/icons/feat_logo.png',
      description: 'Crie funções, classes e funcionalidades do zero',
      available: true
    },
    {
      id: 'fix',
      label: 'Fix',
      icon: '/assets/icons/fix_logo.png',
      description: 'Debugue códigos e encontre bugs',
      available: false
    },
    {
      id: 'style',
      label: 'Style',
      icon: '/assets/icons/style_logo.png',
      description: 'Centralize divs e mexa com estilização',
      available: false
    }
  ];

  readonly selectedAvailable = computed(() => this.modes.find(m => m.id === this.selectedMode())?.available ?? false);

  selectMode(mode: BattleMode): void {
    if (!this.modes.find(m => m.id === mode)?.available) {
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