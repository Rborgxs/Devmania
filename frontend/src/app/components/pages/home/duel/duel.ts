import { Component, DestroyRef, OnInit, PLATFORM_ID, computed, effect, inject, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { DuelSession } from '../../../../services/duel-session';
import { DuelHeader } from './components/duel-header/duel-header';
import { DuelProblemPanel } from './components/duel-problem-panel/duel-problem-panel';
import { DuelEditor } from './components/duel-editor/duel-editor';
import { DuelOutput } from './components/duel-output/duel-output';
import { DuelResult } from './components/duel-result/duel-result';
import { DuelDialogs } from './components/duel-dialogs/duel-dialogs';
import { DuelChat } from './components/duel-chat/duel-chat';
import { BattleScene } from '../../../../shared/battle-scene/battle-scene';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { SkipNotice } from './components/skip-notice/skip-notice';
import { DuelBanner } from './components/duel-banner/duel-banner';

// A cena de oponente encontrado fica na tela por 3 segundos antes da partida.
export const FOUND_SCENE_MS = 3000;

@Component({
  selector: 'app-duel',
  standalone: true,
  imports: [DuelHeader, DuelProblemPanel, DuelEditor, DuelOutput, DuelResult, DuelDialogs, DuelChat, BattleScene, PxIcon, SkipNotice, DuelBanner],
  providers: [DuelSession],
  host: { id: 'duel' },
  templateUrl: './duel.html',
  styleUrl: './duel.css'
})
export class Duel implements OnInit {
  readonly session = inject(DuelSession);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly forfeitOpen = signal(false);
  readonly reportOpen = signal(false);
  readonly skipOpen = signal(false);
  readonly chatOpen = signal(false);
  readonly foundScene = signal(false);
  readonly unreadChat = signal(0);

  readonly graceSeconds = computed(() => Math.ceil((this.session.opponentGraceLeftMs() ?? 0) / 1000));

  constructor() {
    // Mensagens que chegam com o chat fechado viram o contador do botão.
    let seen = 0;
    effect(() => {
      const count = this.session.chat().length;
      untracked(() => {
        if (!this.chatOpen()) this.unreadChat.update(n => n + Math.max(0, count - seen));
        seen = count;
      });
    });
  }

  ngOnInit(): void {
    const matchId = this.route.snapshot.paramMap.get('matchId');
    if (!this.isBrowser) {
      return;
    }
    if (!matchId) {
      void this.router.navigateByUrl('/arena');
      return;
    }

    void this.session.connect(matchId).then(() => {
      // Entrada nova numa partida que acabou de começar: a cena do oponente encontrado.
      const fresh = this.session.isLive() && this.session.round() === 1 && (this.session.remainingMs() ?? 0) > 9 * 60_000;
      if (fresh && !this.session.isPlacement()) {
        this.foundScene.set(true);
        const timer = setTimeout(() => this.foundScene.set(false), FOUND_SCENE_MS);
        this.destroyRef.onDestroy(() => clearTimeout(timer));
      }
    });
  }

  openChat(): void {
    this.chatOpen.set(true);
    this.unreadChat.set(0);
  }

  backToArena(): void {
    void this.router.navigateByUrl('/arena');
  }
}
