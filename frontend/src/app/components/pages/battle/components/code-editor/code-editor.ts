import { Component, computed, inject, signal } from '@angular/core';
import { BattleStateService, LANGUAGE_LABELS } from '../../../../../services/battle-state';
import { MonacoEditor, MonacoLanguage } from '../../../../../shared/monaco-editor/monaco-editor';
import { ProgrammingLanguage } from '../../../../../core/api/api.models';

const MONACO_LANGUAGE: Record<ProgrammingLanguage, MonacoLanguage> = {
  JavaScript: 'javascript',
  Python: 'python',
  CSharp: 'csharp'
};

@Component({
  selector: 'app-code-editor',
  standalone: true,
  imports: [MonacoEditor],
  host: { id: 'code-editor' },
  templateUrl: './code-editor.html',
  styleUrl: './code-editor.css'
})
export class CodeEditor {
  readonly battleState = inject(BattleStateService);

  readonly isMaximized = signal(false);

  readonly functionLabel = computed(() => {
    const starter = this.battleState.starter();
    return starter ? `${LANGUAGE_LABELS[this.battleState.language()]} · ${starter.functionName}(…)` : '';
  });

  readonly monacoLanguage = computed(() => MONACO_LANGUAGE[this.battleState.language()]);

  readonly readOnly = computed(() => !this.battleState.quest()?.playable);

  copyCode(): void {
    void navigator.clipboard.writeText(this.battleState.currentCode());
  }

  toggleMaximize(): void {
    this.isMaximized.update(v => !v);
  }

  restoreCode(): void {
    this.battleState.resetCode();
  }
}
