import { Component, DestroyRef, ElementRef, PLATFORM_ID, afterNextRender, computed, inject, output, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { DuelSession } from '../../../../../../services/duel-session';
import { MonacoEditor } from '../../../../../../shared/monaco-editor/monaco-editor';
import { BLOCKED_MESSAGE, guardClipboard } from '../../../../../../shared/clipboard-guard';
import { TestResult } from '../../../../../../core/api/api.models';
import { formatClock } from '../../duel-format';
import { StylePreview } from '../style-preview/style-preview';

/**
 * Editor do duelo (Monaco, JavaScript), as ações da rodada e o terminal com o resultado dos testes.
 * Copiar e colar ficam bloqueados no editor e no terminal (seção 4.5).
 */
@Component({
  selector: 'app-duel-editor',
  standalone: true,
  imports: [MonacoEditor, StylePreview],
  host: { id: 'duel-editor' },
  templateUrl: './duel-editor.html',
  styleUrl: './duel-editor.css'
})
export class DuelEditor {
  readonly session = inject(DuelSession);

  readonly forfeitRequested = output<void>();

  private readonly terminal = viewChild<ElementRef<HTMLElement>>('terminal');
  private readonly destroyRef = inject(DestroyRef);
  private lastBlockedNotice = 0;

  readonly opponentName = computed(() => this.session.opponent()?.displayName ?? 'Adversário');

  /** Style: a entrega pede confirmação ("deseja mesmo entregar assim?", seção 4.3). */
  readonly confirmingStyle = signal(false);

  /** Style: o que está acontecendo na rodada, numa linha. */
  readonly styleStatus = computed(() => {
    if (this.session.styleEvaluating()) return 'Avaliando as duas telas no navegador isolado…';
    const scores = this.session.styleScores();
    const me = this.session.me();
    if (me?.styleSubmitted) {
      return this.session.opponent()?.styleSubmitted
        ? 'As duas telas foram entregues.'
        : `Tela entregue. Assistindo ${this.opponentName()} até ele entregar ou o tempo acabar.`;
    }
    if (scores && scores.round === this.session.round() - 1) {
      return `Rodada anterior: você ${scores.scores[me?.userId ?? ''] ?? '—'} · ${this.opponentName()} ${
        scores.scores[this.session.opponent()?.userId ?? ''] ?? '—'
      }.`;
    }
    return 'Copie a tela de referência em HTML e CSS. Vence quem ficar mais parecido (nota de 0 a 100).';
  });

  /** Fix: bugs corrigidos de cada um (o adversário aparece só como número, seção 9.2). */
  readonly progressBars = computed(() => {
    const total = this.session.fixTotal();
    const percent = (solved: number) => (total > 0 ? Math.round((solved / total) * 100) : 0);
    const me = this.session.me()?.fixSolved ?? 0;
    const opponent = this.session.opponent()?.fixSolved ?? 0;
    return [
      { label: 'Você', solved: me, total, percent: percent(me), mine: true },
      { label: this.opponentName(), solved: opponent, total, percent: percent(opponent), mine: false }
    ];
  });

  /** Linha de estado da fila de validação única da partida. */
  readonly queueLine = computed(() => {
    const validating = this.session.validating();
    const mine = this.session.mySubmission();
    if (mine.kind === 'validating') return this.session.isFix() ? 'Seu projeto está sendo testado…' : 'Seu código está sendo testado…';
    if (this.session.isFix()) return null;
    if (mine.kind === 'queued') {
      return validating && validating !== this.session.you()
        ? `Na fila (posição ${mine.position}). ${this.opponentName()} está sendo testado agora.`
        : `Na fila de validação (posição ${mine.position}).`;
    }
    if (validating && validating !== this.session.you()) return `${this.opponentName()} está sendo testado agora.`;
    return null;
  });

  readonly result = computed(() => {
    const mine = this.session.mySubmission();
    return mine.kind === 'result' ? mine.result : null;
  });

  readonly discardedMessage = computed(() => {
    const mine = this.session.mySubmission();
    return mine.kind === 'discarded' ? mine.message : null;
  });

  readonly skipLabel = computed(() => {
    const me = this.session.me();
    const unlocks = this.session.skipUnlocksInMs();
    if (this.session.skipRequest()) return 'Pedido de pulo pendente';
    if (unlocks !== null && unlocks > 0) return `Pular (em ${formatClock(unlocks)})`;
    return `Pular (${me?.skipsLeft ?? 0})`;
  });

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      afterNextRender(() => {
        const element = this.terminal()?.nativeElement;
        if (element) {
          this.destroyRef.onDestroy(guardClipboard(element, () => this.onBlocked()));
        }
      });
    }
  }

  onSubmitClick(): void {
    if (this.session.isStyle()) {
      this.confirmingStyle.set(true);
      return;
    }
    void this.session.submit();
  }

  confirmStyle(): void {
    this.confirmingStyle.set(false);
    void this.session.submit();
  }

  onBlocked(): void {
    // Um aviso a cada 4 s, para não encher a tela a cada tecla.
    const now = Date.now();
    if (now - this.lastBlockedNotice > 4000) {
      this.lastBlockedNotice = now;
      this.session.notify('warning', BLOCKED_MESSAGE);
    }
  }

  testLine(test: TestResult): string {
    const label = test.hidden ? `Teste oculto ${test.order}` : `Teste ${test.order}`;
    if (test.passed) return `✔ ${label}`;
    return `✘ ${label}${test.message ? `: ${test.message}` : ''}`;
  }
}
