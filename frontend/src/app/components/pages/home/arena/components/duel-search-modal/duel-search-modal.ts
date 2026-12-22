import { Component, OnDestroy, OnInit, PLATFORM_ID, computed, inject, input, output } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { GameMode } from '../../../../../../core/api/duel.models';
import { MatchmakingService } from '../../../../../../services/matchmaking';
import { AuthService } from '../../../../../../services/auth';
import { BattleScene } from '../../../../../../shared/battle-scene/battle-scene';

@Component({
  selector: 'app-duel-search-modal',
  standalone: true,
  imports: [BattleScene],
  host: { id: 'duel-search-modal' },
  templateUrl: './duel-search-modal.html',
  styleUrl: './duel-search-modal.css'
})
export class DuelSearchModal implements OnInit, OnDestroy {
  mode = input<GameMode>('Fit');
  cancel = output<void>();

  readonly matchmaking = inject(MatchmakingService);
  // A cena da fila mostra a sua skin na faixa de baixo.
  private readonly auth = inject(AuthService);
  readonly mySkin = computed(() => this.auth.player()?.skin ?? null);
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
