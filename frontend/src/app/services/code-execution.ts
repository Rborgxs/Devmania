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
    const action = debug ? 'Debug' : 'Rodar';
    this.battleState.consoleOutput.set({ action, pending: true, response: null, error: null });

    this.api.run(quest.id, this.battleState.currentCode(), this.battleState.language()).subscribe({
      next: result => {
        this.battleState.setRunResult(result);
        this.battleState.consoleOutput.set({ action, pending: false, response: result, error: null });
        this.battleState.running.set(false);
      },
      error: err => {
        const message = toApiError(err).message;
        this.battleState.actionError.set(message);
        this.battleState.consoleOutput.set({ action, pending: false, response: null, error: message });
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
    this.battleState.consoleOutput.set({ action: 'Verificar', pending: true, response: null, error: null });

    this.api.submit(quest.id, this.battleState.currentCode(), this.battleState.language()).subscribe({
      next: result => {
        this.battleState.setSubmitResult(result);
        this.battleState.consoleOutput.set({ action: 'Verificar', pending: false, response: result, error: null });
        this.battleState.setSubmitPhase(result.passed ? 'victory' : 'idle');
      },
      error: err => {
        const message = toApiError(err).message;
        this.battleState.actionError.set(message);
        this.battleState.consoleOutput.set({ action: 'Verificar', pending: false, response: null, error: message });
        this.battleState.setSubmitPhase('idle');
      }
    });
  }
}
