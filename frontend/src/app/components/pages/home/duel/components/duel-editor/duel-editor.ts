import { Component, computed, effect, inject, signal } from '@angular/core';
import { DuelSession } from '../../../../../../services/duel-session';
import { MonacoEditor } from '../../../../../../shared/monaco-editor/monaco-editor';
import { BLOCKED_MESSAGE } from '../../../../../../shared/clipboard-guard';
import { injectMotion } from '../../../../../../shared/motion/motion';

// Editor do duelo: uma aba (no Fix, uma por arquivo) e a barra de status com o progresso do oponente.
// Copiar e colar ficam bloqueados.
@Component({
  selector: 'app-duel-editor',
  standalone: true,
  imports: [MonacoEditor],
  host: { id: 'duel-editor' },
  templateUrl: './duel-editor.html',
  styleUrl: './duel-editor.css'
})
export class DuelEditor {
  readonly session = inject(DuelSession);

  readonly cursor = signal({ line: 1, column: 1 });
  private lastBlockedNotice = 0;
  private readonly motion = injectMotion();

  constructor() {
    // A borda do editor brilha verde quando o Testar passa e vermelha quando falha.
    effect(() => {
      const test = this.session.lastTest();
      if (test) this.flash(test.passed ? 'rgba(108, 192, 112, 0.95)' : 'rgba(255, 106, 85, 0.95)');
    });
  }

  private flash(color: string): void {
    void this.motion.run((gsap, host) => {
      const editor = host.querySelector('.editor');
      if (editor) gsap.fromTo(editor, { boxShadow: `0 0 0 4px ${color}, 0 0 24px ${color}` }, { boxShadow: '0 0 0 0px rgba(0, 0, 0, 0)', duration: 0.9, ease: 'power2.out', clearProps: 'boxShadow' });
    });
  }

  readonly tabs = computed(() => {
    if (this.session.isFix()) return this.session.filePaths();
    return [this.session.isStyle() ? 'tela.html' : 'solucao.js'];
  });

  readonly activeTab = computed(() => (this.session.isFix() ? this.session.activeFile() : this.tabs()[0]));
  readonly languageLabel = computed(() => (this.session.isStyle() ? 'HTML + CSS' : 'JavaScript'));
  readonly badge = computed(() => (this.session.isStyle() ? 'HTML' : 'JS'));

  // Nunca o código: só a contagem (Fit), os bugs (Fix) ou se entregou (Style).
  readonly opponentProgress = computed(() => {
    const opponent = this.session.opponent();
    if (!opponent) return '';
    if (this.session.isFix()) return `Oponente: ${opponent.fixSolved}/${this.session.fixTotal()} bugs`;
    if (this.session.isStyle()) return opponent.styleSubmitted ? 'Oponente: entregou' : 'Oponente: editando';
    const progress = this.session.opponentProgress();
    return progress ? `Oponente: ${progress.passed}/${progress.total} testes` : 'Oponente: —';
  });

  name(path: string | null): string {
    return path?.split('/').pop() ?? '';
  }

  select(path: string): void {
    if (this.session.isFix()) this.session.selectFile(path);
  }

  onBlocked(): void {
    // Um aviso a cada 4 s, para não encher a tela a cada tecla.
    const now = Date.now();
    if (now - this.lastBlockedNotice > 4000) {
      this.lastBlockedNotice = now;
      this.session.notify('warning', BLOCKED_MESSAGE);
    }
  }
}
