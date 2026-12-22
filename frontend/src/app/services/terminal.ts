import { Injectable, inject, signal } from '@angular/core';
import { PracticeApi } from '../core/api/practice-api';
import { toApiError } from '../core/api/api-error';
import { BattleStateService } from './battle-state';

export interface TerminalLine {
  id: string;
  type: 'command' | 'output' | 'error';
  text: string;
}

const WELCOME: TerminalLine = {
  id: 'boas-vindas',
  type: 'output',
  text: 'Terminal do DevMania. Digite "ajuda" para ver os comandos disponíveis.'
};

@Injectable({ providedIn: 'root' })
export class TerminalService {
  private readonly api = inject(PracticeApi);
  private readonly battleState = inject(BattleStateService);

  lines = signal<TerminalLine[]>([WELCOME]);

  runCommand(input: string): void {
    const trimmed = input.trim();
    if (!trimmed) {
      return;
    }

    if (trimmed === 'limpar' || trimmed === 'clear') {
      this.clear();
      return;
    }

    // A quest aberta vai junto: ls e cat respondem com os arquivos dela.
    const questId = this.battleState.training() ? undefined : this.battleState.quest()?.id;
    this.append('command', trimmed);
    this.api.terminal(trimmed, questId).subscribe({
      next: response => {
        if (response.output) {
          this.append(response.accepted ? 'output' : 'error', response.output);
        }
      },
      error: err => this.append('output', toApiError(err).message)
    });
  }

  clear(): void {
    this.lines.set([WELCOME]);
  }

  private append(type: TerminalLine['type'], text: string): void {
    this.lines.update(lines => [...lines, { id: crypto.randomUUID(), type, text }]);
  }
}
