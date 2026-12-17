import { Component, OnDestroy, OnInit, PLATFORM_ID, computed, inject, input, output } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { GameMode } from '../../../../../../core/api/duel.models';
import { MatchmakingService } from '../../../../../../services/matchmaking';

/**
 * Busca de oponente (seção 5.5): entra na fila ao abrir e mostra a faixa de rating abrindo a cada
 * minuto (±50, ±100, ±200, ±250…). Quando o servidor acha o par, o service abre a tela do duelo.
 */
@Component({
  selector: 'app-duel-search-modal',
  standalone: true,
  imports: [],
  host: { id: 'duel-search-modal' },
  templateUrl: './duel-search-modal.html',
  styleUrl: './duel-search-modal.css'
})
export class DuelSearchModal implements OnInit, OnDestroy {
  mode = input<GameMode>('Fit');
  cancel = output<void>();

  readonly matchmaking = inject(MatchmakingService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly formattedTime = computed(() => {
    const total = this.matchmaking.waitedSeconds();
    const minutes = Math.floor(total / 60);
    const seconds = total % 60;
    return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
  });

  readonly progressPercent = computed(() => Math.round(this.matchmaking.stepProgress() * 100));

  ngOnInit(): void {
    if (this.isBrowser) {
      void this.matchmaking.enter(this.mode());
    }
  }

  async cancelSearch(): Promise<void> {
    await this.matchmaking.leave();
    this.cancel.emit();
  }

  retry(): void {
    void this.matchmaking.enter(this.mode());
  }

  ngOnDestroy(): void {
    // Saiu da tela sem achar partida (cancelou ou navegou): deixa a fila.
    if (this.matchmaking.searching()) {
      void this.matchmaking.leave();
    }
  }
}
