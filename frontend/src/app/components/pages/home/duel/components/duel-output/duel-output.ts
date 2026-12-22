import { Component, DestroyRef, ElementRef, PLATFORM_ID, afterNextRender, computed, inject, output, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { DuelSession } from '../../../../../../services/duel-session';
import { TestResult } from '../../../../../../core/api/api.models';
import { BLOCKED_MESSAGE, guardClipboard } from '../../../../../../shared/clipboard-guard';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { StylePreview } from '../style-preview/style-preview';
import { formatClock } from '../../duel-format';

// Coluna da direita: o Output (só leitura) e as ações da rodada.
@Component({
  selector: 'app-duel-output',
  standalone: true,
  imports: [PxIcon, StylePreview],
  host: { id: 'duel-output' },
  templateUrl: './duel-output.html',
  styleUrl: './duel-output.css'
})
export class DuelOutput {
  readonly session = inject(DuelSession);
  readonly forfeitRequested = output<void>();
  readonly skipRequested = output<void>();

  readonly confirmingStyle = signal(false);
  private readonly lines = viewChild<ElementRef<HTMLElement>>('lines');
  private readonly destroyRef = inject(DestroyRef);
  private lastBlockedNotice = 0;

  readonly opponentName = computed(() => this.session.opponent()?.displayName ?? 'Oponente');

  readonly submission = computed(() => {
    const mine = this.session.mySubmission();
    return mine.kind === 'result' ? mine.result : null;
  });

  // O Output mostra o que veio por último: o Testar ou o Enviar.
  readonly shown = computed(() => {
    if (this.session.lastOutput() === 'test') return { kind: 'test' as const, result: this.session.lastTest() };
    if (this.session.lastOutput() === 'submit') return { kind: 'submit' as const, result: this.submission() };
    return null;
  });

  readonly queueLine = computed(() => {
    const validating = this.session.validating();
    const mine = this.session.mySubmission();
    if (mine.kind === 'validating') return this.session.isFix() ? 'Seu projeto está sendo testado…' : 'Seu envio está sendo testado…';
    if (this.session.isFix()) return null;
    if (mine.kind === 'queued') {
      return validating && validating !== this.session.you()
        ? `Na fila (posição ${mine.position}). ${this.opponentName()} está sendo testado agora.`
        : `Na fila de validação (posição ${mine.position}).`;
    }
    if (validating && validating !== this.session.you()) return `${this.opponentName()} está sendo testado agora.`;
    return null;
  });

  readonly discarded = computed(() => {
    const mine = this.session.mySubmission();
    return mine.kind === 'discarded' ? mine.message : null;
  });

  readonly summary = computed(() => {
    const shown = this.shown();
    if (!shown?.result || shown.result.compileError) return null;
    const scope = shown.kind === 'test' ? (this.session.isFix() ? 'do projeto' : 'públicos') : '';
    return `${shown.result.passedTests}/${shown.result.totalTests} testes ${scope} passaram`.replace('  ', ' ');
  });

  // Pular: depois de 30 s, com pulos sobrando; o pedido espera o oponente por 15 s.
  readonly skipLabel = computed(() => {
    const request = this.session.skipRequest();
    if (request && request.requestedBy === this.session.you()) {
      return `Aguardando… ${Math.ceil((this.session.skipLeftMs() ?? 0) / 1000)}s`;
    }
    const unlocks = this.session.skipUnlocksInMs();
    if (unlocks !== null && unlocks > 0) return `Pular (${formatClock(unlocks)})`;
    return `Pular (${this.session.me()?.skipsLeft ?? 0})`;
  });

  readonly styleStatus = computed(() => {
    if (this.session.styleEvaluating()) return 'Avaliando as duas telas…';
    const me = this.session.me();
    if (me?.styleSubmitted) {
      return this.session.opponent()?.styleSubmitted ? 'As duas telas foram entregues.' : `Tela entregue. Assistindo ${this.opponentName()}.`;
    }
    return 'A prévia atualiza enquanto você escreve.';
  });

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      afterNextRender(() => {
        const element = this.lines()?.nativeElement;
        if (element) this.destroyRef.onDestroy(guardClipboard(element, () => this.onBlocked()));
      });
    }
  }

  submit(): void {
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

  testLine(test: TestResult): string {
    const label = test.hidden ? `Teste oculto ${test.order}` : `Teste ${test.order}`;
    const input = test.inputJson ? args(test.inputJson) : null;
    if (test.passed) return input !== null ? `${label} · ${input} → ${test.actualJson ?? test.expectedJson}` : label;
    if (test.hidden || input === null) return `${label}${test.message ? ': ' + test.message : ''}`;
    return `${label} · ${input} → esperado ${test.expectedJson}, recebido ${test.actualJson ?? test.message ?? '—'}`;
  }

  private onBlocked(): void {
    const now = Date.now();
    if (now - this.lastBlockedNotice > 4000) {
      this.lastBlockedNotice = now;
      this.session.notify('warning', BLOCKED_MESSAGE);
    }
  }
}

function args(inputJson: string): string {
  try {
    const parsed = JSON.parse(inputJson) as unknown;
    return Array.isArray(parsed) ? parsed.map(a => JSON.stringify(a)).join(', ') : inputJson;
  } catch {
    return inputJson;
  }
}
