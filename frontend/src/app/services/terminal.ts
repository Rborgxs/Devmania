import { Injectable, inject, signal } from '@angular/core';
import { TerminalLine } from '../models/terminal';
import { PracticeApi } from '../core/api/practice-api';
import { toApiError } from '../core/api/api-error';

const WELCOME: TerminalLine = {
  id: 'boas-vindas',
  type: 'output',
  text: 'Terminal do DevMania. Digite "ajuda" para ver os comandos disponíveis.'
};

/**
 * CMD da Prática (seção 10.6). Não é um terminal de verdade: o servidor só aceita os comandos da
 * lista e devolve respostas prontas. "limpar" é tratado aqui mesmo, sem chamar a API.
 */
@Injectable({ providedIn: 'root' })
export class TerminalService {
  private readonly api = inject(PracticeApi);

  lines = signal<TerminalLine[]>([WELCOME]);

  runCommand(input: string): void {
    const trimmed = input.trim();
    if (!trimmed) {
      return;
    }

    if (trimmed === 'limpar' || trimmed === 'clear') {
      this.lines.set([WELCOME]);
      return;
    }

    this.append('command', trimmed);
    this.api.terminal(trimmed).subscribe({
      next: response => {
        if (response.output) {
          this.append('output', response.output);
        }
      },
      error: err => this.append('output', toApiError(err).message)
    });
  }

  private append(type: TerminalLine['type'], text: string): void {
    this.lines.update(lines => [...lines, { id: crypto.randomUUID(), type, text }]);
  }
}
