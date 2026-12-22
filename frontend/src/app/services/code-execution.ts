import { Injectable, inject } from '@angular/core';
import { BattleStateService, clockLabel } from './battle-state';
import { PracticeApi } from '../core/api/practice-api';
import { AcademyApi } from '../core/api/academy-api';
import { toApiError } from '../core/api/api-error';

// Testar (só os testes públicos) e Rodar / Enviar (todos, no servidor). O resultado aparece no Output.
@Injectable({ providedIn: 'root' })
export class CodeExecutionService {
  private readonly battleState = inject(BattleStateService);
  private readonly api = inject(PracticeApi);
  private readonly academy = inject(AcademyApi);

  runPublicTests(debug = false): void {
    const quest = this.battleState.quest();
    if (!quest || this.battleState.running()) return;

    this.battleState.running.set(true);
    this.battleState.actionError.set(null);
    this.battleState.showLogs.set(debug);
    const action = debug ? 'Debug' : 'Rodar';
    const at = clockLabel();
    this.battleState.consoleOutput.set({ action, pending: true, response: null, error: null, at });

    const training = this.battleState.training();
    const files = this.battleState.isProject() ? this.battleState.editedFiles() : undefined;
    const code = this.battleState.solutionCode();
    const run$ = training
      ? this.academy.run(training.id, this.battleState.trainingOrder(), code)
      : this.api.run(quest.id, code, this.battleState.language(), files);
    run$.subscribe({
      next: result => {
        this.battleState.setRunResult(result);
        this.battleState.consoleOutput.set({ action, pending: false, response: result, error: null, at });
        this.battleState.running.set(false);
      },
      error: err => {
        const message = toApiError(err).message;
        this.battleState.actionError.set(message);
        this.battleState.consoleOutput.set({ action, pending: false, response: null, error: message, at });
        this.battleState.running.set(false);
      }
    });
  }

  submitHiddenTests(): void {
    const quest = this.battleState.quest();
    if (!quest || this.battleState.submitPhase() === 'processing') return;

    this.battleState.setSubmitPhase('processing');
    this.battleState.actionError.set(null);
    const at = clockLabel();
    this.battleState.consoleOutput.set({ action: 'Verificar', pending: true, response: null, error: null, at });

    const code = this.battleState.solutionCode();
    const training = this.battleState.training();
    if (training) {
      this.academy.submit(training.id, this.battleState.trainingOrder(), code).subscribe({
        next: result => {
          this.battleState.setTrainingResult(result);
          this.battleState.consoleOutput.set({
            action: 'Verificar', pending: false, response: { ...result, reward: null, alreadyCompleted: false }, error: null, at
          });
          this.battleState.setSubmitPhase(result.passed ? 'victory' : 'idle');
        },
        error: err => this.fail(err, at)
      });
      return;
    }

    const files = this.battleState.isProject() ? this.battleState.editedFiles() : undefined;
    this.api.submit(quest.id, code, this.battleState.language(), files).subscribe({
      next: result => {
        this.battleState.setSubmitResult(result);
        this.battleState.consoleOutput.set({ action: 'Verificar', pending: false, response: result, error: null, at });
        this.battleState.setSubmitPhase(result.passed ? 'victory' : 'idle');
      },
      error: err => this.fail(err, at)
    });
  }

  private fail(err: unknown, at: string): void {
    const message = toApiError(err).message;
    this.battleState.actionError.set(message);
    this.battleState.consoleOutput.set({ action: 'Verificar', pending: false, response: null, error: message, at });
    this.battleState.setSubmitPhase('idle');
  }
}
