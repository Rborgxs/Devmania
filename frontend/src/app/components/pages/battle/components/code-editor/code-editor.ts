import { Component, signal, effect, inject, computed, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BattleStateService } from '../../../../../services/battle-state';

/**
 * Editor da Prática. Cada mudança vai direto para o estado (assim Rodar e Verificar sempre usam o
 * texto atual). O editor só recarrega o texto quando muda a quest ou a linguagem: aí mostra o
 * rascunho daquela linguagem ou o código inicial.
 */
@Component({
  selector: 'app-code-editor',
  standalone: true,
  imports: [FormsModule],
  host: { id: 'code-editor' },
  templateUrl: './code-editor.html',
  styleUrl: './code-editor.css'
})
export class CodeEditor {
  battleState = inject(BattleStateService);

  isMaximized = signal(false);
  localCode = '';

  readonly functionLabel = computed(() => {
    const starter = this.battleState.starter();
    return starter ? `${starter.functionName}(…)` : '';
  });

  constructor() {
    effect(() => {
      this.battleState.quest()?.id;
      this.battleState.language();
      untracked(() => {
        this.localCode = this.battleState.currentCode();
      });
    });
  }

  onCodeChange(newCode: string): void {
    this.localCode = newCode;
    this.battleState.updateCode(newCode);
  }

  copyCode(): void {
    navigator.clipboard.writeText(this.localCode);
  }

  toggleMaximize(): void {
    this.isMaximized.update(v => !v);
  }

  onTab(event: Event): void {
    event.preventDefault();
    const textarea = event.target as HTMLTextAreaElement;
    const start = textarea.selectionStart;
    const end = textarea.selectionEnd;
    this.onCodeChange(this.localCode.slice(0, start) + '  ' + this.localCode.slice(end));
    queueMicrotask(() => {
      textarea.selectionStart = textarea.selectionEnd = start + 2;
    });
  }

  restoreCode(): void {
    this.battleState.resetCode();
    this.localCode = this.battleState.currentCode();
  }
}
