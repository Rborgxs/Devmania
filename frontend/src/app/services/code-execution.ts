import { Injectable, inject } from '@angular/core';
import { BattleStateService } from './battle-state';
import { PracticeApi } from '../core/api/practice-api';
import { toApiError } from '../core/api/api-error';

@Injectable({ providedIn: 'root' })
export class CodeExecutionService {
  private readonly battleState = inject(BattleStateService);
  private readonly api = inject(PracticeApi);

  runPublicTests(debug = false): void {
    const quest = this.battleState.quest();
    if (!quest || this.battleState.running()) return;

    this.battleState.running.set(true);
    this.battleState.actionError.set(null);
    this.battleState.showLogs.set(debug);
    this.battleState.setActiveTab('testes');

    this.api.run(quest.id, this.battleState.currentCode(), this.battleState.language()).subscribe({
      next: result => {
        this.battleState.setRunResult(result);
        this.battleState.running.set(false);
      },
      error: err => {
        this.battleState.actionError.set(toApiError(err).message);
        this.battleState.running.set(false);
      }
    });
  }

  submitHiddenTests(): void {
    const quest = this.battleState.quest();
    if (!quest || this.battleState.submitPhase() === 'processing') return;

    this.battleState.setSubmitPhase('processing');
    this.battleState.actionError.set(null);
    this.battleState.setActiveTab('resultados');

    this.api.submit(quest.id, this.battleState.currentCode(), this.battleState.language()).subscribe({
      next: result => {
        this.battleState.setSubmitResult(result);
        this.battleState.setSubmitPhase(result.passed ? 'victory' : 'idle');
      },
      error: err => {
        this.battleState.actionError.set(toApiError(err).message);
        this.battleState.setSubmitPhase('idle');
      }
    });
  }
}
