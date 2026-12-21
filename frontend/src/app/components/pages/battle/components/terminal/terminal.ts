import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TerminalService } from '../../../../../services/terminal';
import { BattleStateService } from '../../../../../services/battle-state';
import { TestResult } from '../../../../../core/api/api.models';

type ConsoleTab = 'terminal' | 'cmd';

@Component({
  selector: 'app-terminal',
  standalone: true,
  imports: [FormsModule],
  host: { id: 'terminal' },
  templateUrl: './terminal.html',
  styleUrl: './terminal.css'
})
export class Terminal {
  readonly terminalService = inject(TerminalService);
  readonly battleState = inject(BattleStateService);

  readonly tab = signal<ConsoleTab>('terminal');
  readonly draft = signal('');

  readonly output = this.battleState.consoleOutput;

  readonly summary = computed(() => {
    const output = this.output();
    const response = output?.response;
    if (!output || !response) return null;
    if (response.compileError) return { ok: false, text: response.message ?? 'O código não compilou.' };
    const passed = response.passedTests === response.totalTests && response.totalTests > 0;
    const scope = output.action === 'Verificar' ? 'todos os testes' : 'testes públicos';
    return {
      ok: passed,
      text: `${output.action}: ${response.passedTests} de ${response.totalTests} ${scope} passaram.`
    };
  });

  runCommand(): void {
    this.terminalService.runCommand(this.draft());
    this.draft.set('');
  }

  testLine(test: TestResult): string {
    const label = test.hidden ? `Teste oculto ${test.order}` : `Teste ${test.order}`;
    if (test.passed) return `✔ ${label} (${test.timeMs} ms)`;
    return `✘ ${label}${test.message ? `: ${test.message}` : ''}`;
  }
}
