import { Component, HostListener, computed, inject, signal } from '@angular/core';
import { BattleStateService, LANGUAGE_LABELS, LANGUAGE_SHORT } from '../../../../../services/battle-state';
import { MonacoEditor, MonacoLanguage } from '../../../../../shared/monaco-editor/monaco-editor';
import { ProgrammingLanguage } from '../../../../../core/api/api.models';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';

const MONACO_LANGUAGE: Record<ProgrammingLanguage, MonacoLanguage> = {
  JavaScript: 'javascript',
  Python: 'python',
  CSharp: 'csharp'
};

// Editor com abas de arquivo (como no VS Code), modo foco e barra de status.
@Component({
  selector: 'app-code-editor',
  standalone: true,
  imports: [MonacoEditor, PxIcon],
  host: { id: 'code-editor' },
  templateUrl: './code-editor.html',
  styleUrl: './code-editor.css'
})
export class CodeEditor {
  readonly battleState = inject(BattleStateService);

  readonly focusMode = signal(false);
  readonly cursor = signal({ line: 1, column: 1 });
  readonly languageShort = LANGUAGE_SHORT;

  readonly monacoLanguage = computed(() => MONACO_LANGUAGE[this.battleState.language()]);
  readonly languageLabel = computed(() => LANGUAGE_LABELS[this.battleState.language()]);
  readonly readOnly = computed(() => !this.battleState.quest()?.playable || this.battleState.activeFile()?.editable === false);

  name(path: string): string {
    return path.split('/').pop() ?? path;
  }

  editable(path: string): boolean {
    return this.battleState.files().find(f => f.path === path)?.editable ?? false;
  }

  toggleFocus(): void {
    this.focusMode.update(v => !v);
  }

  @HostListener('document:keydown.escape')
  leaveFocus(): void {
    this.focusMode.set(false);
  }
}
