import { Component, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TerminalService } from '../../../../../services/terminal';
import { BattleStateService } from '../../../../../services/battle-state';
import { TestResult } from '../../../../../core/api/api.models';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';

// "Output": resultado dos testes (✔/✘ e o resumo) e, embaixo, o CMD com os comandos da lista branca.
@Component({
  selector: 'app-terminal',
  standalone: true,
  imports: [FormsModule, PxIcon],
  host: { id: 'terminal' },
  templateUrl: './terminal.html',
  styleUrl: './terminal.css'
})
export class Terminal {
  readonly terminalService = inject(TerminalService);
  readonly battleState = inject(BattleStateService);

  readonly draft = signal('');
  readonly output = this.battleState.consoleOutput;
  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  readonly summary = computed(() => {
    const output = this.output();
    const response = output?.response;
    if (!output || !response || response.compileError) return null;
    const passed = response.passedTests === response.totalTests && response.totalTests > 0;
    return { ok: passed, text: `${response.passedTests}/${response.totalTests} testes passaram` };
  });

  constructor() {
    // Sempre na última linha.
    effect(() => {
      this.output();
      this.terminalService.lines();
      const el = this.scroller()?.nativeElement;
      if (el) queueMicrotask(() => (el.scrollTop = el.scrollHeight));
    });
  }

  runCommand(): void {
    this.terminalService.runCommand(this.draft());
    this.draft.set('');
  }

  clear(): void {
    this.battleState.consoleOutput.set(null);
    this.terminalService.clear();
  }

  testLine(test: TestResult): string {
    const label = test.hidden ? `Teste oculto ${test.order}` : `Teste ${test.order}`;
    const input = test.inputJson ? args(test.inputJson) : null;
    if (test.passed) return `${label}${input !== null ? ' · ' + input + ' → ' + (test.actualJson ?? test.expectedJson) : ''}`;
    if (test.hidden || input === null) return `${label}${test.message ? ': ' + test.message : ''}`;
    return `${label} · ${input} → esperado ${test.expectedJson}, recebido ${test.actualJson ?? test.message ?? '—'}`;
  }
}

// A entrada chega como a lista de argumentos: "[[1,2,3]]" vira "[1,2,3]" e "[[1,2],5]" vira "[1,2], 5".
function args(inputJson: string): string {
  try {
    const parsed = JSON.parse(inputJson) as unknown;
    return Array.isArray(parsed) ? parsed.map(a => JSON.stringify(a)).join(', ') : inputJson;
  } catch {
    return inputJson;
  }
}
