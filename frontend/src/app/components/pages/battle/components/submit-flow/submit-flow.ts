import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { BattleStateService } from '../../../../../services/battle-state';

/** Vitória e pop-up de recompensas depois de Verificar (seção 3.3). A recompensa é só ouro. */
@Component({
  selector: 'app-submit-flow',
  standalone: true,
  imports: [],
  host: { id: 'submit-flow' },
  templateUrl: './submit-flow.html',
  styleUrl: './submit-flow.css'
})
export class SubmitFlow {
  battleState = inject(BattleStateService);
  private readonly router = inject(Router);

  formatTime(seconds: number): string {
    const m = Math.floor(seconds / 60);
    const s = seconds % 60;
    return `${m}m ${s}s`;
  }

  viewRewards(): void {
    if (this.battleState.lastRewardSummary()) {
      this.battleState.setSubmitPhase('reward');
    } else {
      this.battleState.setSubmitPhase('idle');
    }
  }

  close(): void {
    this.battleState.setSubmitPhase('idle');
  }

  backToDungeon(): void {
    this.battleState.setSubmitPhase('idle');
    this.router.navigateByUrl('/masmorra');
  }

  goToCommunitySolutions(): void {
    this.battleState.setSubmitPhase('idle');
    this.router.navigateByUrl('/solucoes-comunidade');
  }
}
