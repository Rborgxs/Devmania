import { Component, ElementRef, PLATFORM_ID, computed, effect, inject, untracked, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { DuelSession } from '../../../../../../services/duel-session';
import { MatchEndReason, MatchRewardDto } from '../../../../../../core/api/duel.models';
import { playRewardEntrance } from '../../../../../../shared/animations/duel-animations';
import { difficultyLabel } from '../../duel-format';

@Component({
  selector: 'app-duel-result',
  standalone: true,
  imports: [],
  host: { id: 'duel-result' },
  templateUrl: './duel-result.html',
  styleUrl: './duel-result.css'
})
export class DuelResult {
  readonly session = inject(DuelSession);
  private readonly router = inject(Router);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly card = viewChild<ElementRef<HTMLElement>>('card');
  private readonly goldValue = viewChild<ElementRef<HTMLElement>>('gold');

  readonly reward = this.session.reward;
  readonly summary = this.session.summary;

  readonly title = computed(() => {
    const reward = this.reward();
    if (reward) {
      switch (reward.result) {
        case 'Victory':
          return 'Vitória!';
        case 'Defeat':
          return 'Derrota';
        case 'Annulled':
          return 'Partida anulada';
        case 'PlacementCompleted':
          return 'Colocação concluída!';
      }
    }
    const summary = this.summary();
    if (summary) {
      if (!summary.winnerId) return 'Partida encerrada';
      return summary.winnerId === this.session.you() ? 'Vitória!' : 'Partida encerrada';
    }
    return '';
  });

  readonly defeat = computed(() => this.reward()?.result === 'Defeat');

  readonly reasonText = computed(() => {
    const reward = this.reward();
    return reward ? reasonLabel(reward, this.session.you()) : null;
  });

  readonly scoreText = computed(() => {
    const reward = this.reward();
    const me = this.session.you();
    if (!reward || !me) return null;
    const mine = reward.score[me] ?? 0;
    const theirs = Object.entries(reward.score).find(([id]) => id !== me)?.[1] ?? 0;
    return `${mine} × ${theirs}`;
  });

  readonly solvedText = computed(() => {
    const placement = this.reward()?.placement;
    if (!placement) return null;
    return placement.solved.length ? placement.solved.map(difficultyLabel).join(', ') : 'nenhum';
  });

  constructor() {
    effect(() => {
      const reward = this.reward();
      const card = this.card()?.nativeElement;
      if (reward && card && this.isBrowser) {
        untracked(() => void playRewardEntrance(card, this.goldValue()?.nativeElement ?? null, reward.gold));
      }
    });
  }

  ratingDeltaText(delta: number | null): string {
    if (delta === null) return '';
    return delta > 0 ? `+${delta}` : `${delta}`;
  }

  readonly unranked = computed(() => this.session.kind() === 'Friendly' || this.session.kind() === 'Tournament');

  backToArena(): void {
    void this.router.navigateByUrl(this.session.kind() === 'Friendly' ? '/guilda' : '/arena');
  }
}

function reasonLabel(reward: MatchRewardDto, you: string | null): string {
  const won = reward.result === 'Victory';
  const map: Record<MatchEndReason, string> = {
    RoundsWon: won ? 'Você venceu 2 rodadas.' : 'O adversário venceu 2 rodadas.',
    Forfeit: won ? 'O adversário desistiu.' : 'Você desistiu da partida.',
    Disconnected: won ? 'O adversário caiu e não voltou em 30 segundos.' : 'Você ficou mais de 30 segundos desconectado.',
    Annulled: 'A partida não teve efeito no rating.',
    PlacementCompleted: 'Os 3 desafios da colocação terminaram.'
  };
  return you ? map[reward.reason] : '';
}
