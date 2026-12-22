import { DestroyRef, Injectable, effect, inject, untracked } from '@angular/core';
import { DuelSession, DuelVisualEvent } from '../../../../services/duel-session';
import { SfxName, SfxService } from '../../../../services/sfx';

export const TICK_FROM_SECONDS = 10;
// Mensagem de chat mais velha que isso é histórico, não toca.
const FRESH_CHAT_MS = 10_000;

// Liga os acontecimentos da partida aos efeitos sonoros. Um por tela de duelo.
@Injectable()
export class DuelSfx {
  private readonly session = inject(DuelSession);
  private readonly sfx = inject(SfxService);

  constructor() {
    const sub = this.session.visualEvents.subscribe(event => this.onEvent(event));
    inject(DestroyRef).onDestroy(() => sub.unsubscribe());

    effect(() => {
      const test = this.session.lastTest();
      if (test) untracked(() => this.sfx.play(test.passed ? 'test-pass' : 'test-fail'));
    });

    effect(() => {
      const mine = this.session.mySubmission();
      if (mine.kind === 'result' && !mine.result.passed) untracked(() => this.sfx.play('test-fail'));
    });

    // Envio: sai de "parado" para a fila ou para a validação; no Style, quando a tela é entregue.
    let busy = false;
    effect(() => {
      const kind = this.session.mySubmission().kind;
      const now = kind === 'queued' || kind === 'validating';
      if (now && !busy) untracked(() => this.sfx.play('submit'));
      busy = now;
    });

    let delivered = false;
    effect(() => {
      const now = this.session.me()?.styleSubmitted === true;
      if (now && !delivered) untracked(() => this.sfx.play('submit'));
      delivered = now;
    });

    let lastSecond: number | null = null;
    effect(() => {
      const ms = this.session.remainingMs();
      const live = this.session.isLive();
      const second = ms === null ? null : Math.ceil(ms / 1000);
      if (second !== lastSecond && live && second !== null && second > 0 && second <= TICK_FROM_SECONDS) {
        untracked(() => this.sfx.play('tick'));
      }
      lastSecond = second;
    });

    let seen = 0;
    effect(() => {
      const chat = this.session.chat();
      const you = this.session.you();
      const last = chat.at(-1);
      const fresh = last && Date.now() - Date.parse(last.at) < FRESH_CHAT_MS;
      if (chat.length === seen + 1 && last && last.fromUserId !== you && fresh) untracked(() => this.sfx.play('chat'));
      seen = chat.length;
    });

    effect(() => {
      if (this.session.mustAnswerSkip()) untracked(() => this.sfx.play('skip'));
    });
  }

  private onEvent(event: DuelVisualEvent): void {
    const name = soundFor(event);
    if (name) this.sfx.play(name);
  }
}

export function soundFor(event: DuelVisualEvent): SfxName | null {
  switch (event.type) {
    case 'clash':
      return 'round-start';
    case 'roundResult':
      return event.youWon ? 'round-won' : 'round-lost';
    case 'problemSwap':
      return event.reason === 'Skipped' ? 'skip' : null;
    case 'matchEnd':
      return event.result === 'Victory' ? 'victory' : event.result === 'Defeat' ? 'defeat' : null;
  }
}
