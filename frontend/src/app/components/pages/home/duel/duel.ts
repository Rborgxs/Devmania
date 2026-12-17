import { Component, DestroyRef, ElementRef, OnInit, PLATFORM_ID, computed, inject, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { DuelSession, DuelVisualEvent } from '../../../../services/duel-session';
import { DuelHeader } from './components/duel-header/duel-header';
import { DuelProblemPanel } from './components/duel-problem-panel/duel-problem-panel';
import { DuelEditor } from './components/duel-editor/duel-editor';
import { DuelResult } from './components/duel-result/duel-result';
import { DuelDialogs } from './components/duel-dialogs/duel-dialogs';
import { DuelStage, playBanner, playClash, playRoundResult } from '../../../../shared/animations/duel-animations';
import { avatarSrc, backgroundSrc } from './duel-format';

/**
 * Tela do duelo ao vivo (seções 4.1, 4.5 e 9): conecta no DuelHub, entra na partida e mostra
 * tudo o que o servidor decide. Serve também para a colocação (partida contra o PlacementBot).
 */
@Component({
  selector: 'app-duel',
  standalone: true,
  imports: [DuelHeader, DuelProblemPanel, DuelEditor, DuelResult, DuelDialogs],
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

  readonly background = computed(() => backgroundSrc(this.session.backgroundId()));
  readonly myAvatar = computed(() => avatarSrc(this.session.me()?.avatarUrl));
  readonly opponentAvatar = computed(() => avatarSrc(this.session.opponent()?.avatarUrl));
  readonly graceSeconds = computed(() => Math.ceil((this.session.opponentGraceLeftMs() ?? 0) / 1000));

  private readonly stageRoot = viewChild<ElementRef<HTMLElement>>('stage');
  private readonly stageLeft = viewChild<ElementRef<HTMLElement>>('stageLeft');
  private readonly stageRight = viewChild<ElementRef<HTMLElement>>('stageRight');
  private readonly stageFlash = viewChild<ElementRef<HTMLElement>>('stageFlash');
  private readonly stageBanner = viewChild<ElementRef<HTMLElement>>('stageBanner');
  private readonly stageLeftHp = viewChild<ElementRef<HTMLElement>>('stageLeftHp');
  private readonly stageRightHp = viewChild<ElementRef<HTMLElement>>('stageRightHp');
  private readonly swapBanner = viewChild<ElementRef<HTMLElement>>('swapBanner');

  /** As animações tocam uma depois da outra: o fim da rodada antes do embate da próxima. */
  private animations: Promise<void> = Promise.resolve();

  ngOnInit(): void {
    const matchId = this.route.snapshot.paramMap.get('matchId');
    if (!this.isBrowser) {
      return;
    }
    if (!matchId) {
      void this.router.navigateByUrl('/arena');
      return;
    }

    const subscription = this.session.visualEvents.subscribe(event => this.enqueue(event));
    this.destroyRef.onDestroy(() => subscription.unsubscribe());

    void this.session.connect(matchId).then(() => {
      // Ao entrar com a rodada em andamento, o embate de abertura toca uma vez.
      if (this.session.isLive() && this.session.round() === 1 && (this.session.remainingMs() ?? 0) > 9 * 60_000) {
        this.enqueue({ type: 'clash', round: 1 });
      }
    });
  }

  backToArena(): void {
    void this.router.navigateByUrl('/arena');
  }

  private enqueue(event: DuelVisualEvent): void {
    this.animations = this.animations.then(() => this.play(event)).catch(() => undefined);
  }

  private async play(event: DuelVisualEvent): Promise<void> {
    const stage = this.stage();
    switch (event.type) {
      case 'clash':
        if (stage) await playClash(stage, event.round);
        break;
      case 'roundResult':
        if (stage) await playRoundResult(stage, event.youWon);
        break;
      case 'problemSwap': {
        const banner = this.swapBanner()?.nativeElement;
        if (banner) await playBanner(banner);
        break;
      }
      case 'matchEnd':
        break;
    }
  }

  private stage(): DuelStage | null {
    const root = this.stageRoot()?.nativeElement;
    const left = this.stageLeft()?.nativeElement;
    const right = this.stageRight()?.nativeElement;
    const flash = this.stageFlash()?.nativeElement;
    const banner = this.stageBanner()?.nativeElement;
    const leftHp = this.stageLeftHp()?.nativeElement;
    const rightHp = this.stageRightHp()?.nativeElement;
    return root && left && right && flash && banner && leftHp && rightHp ? { root, left, right, flash, banner, leftHp, rightHp } : null;
  }
}
