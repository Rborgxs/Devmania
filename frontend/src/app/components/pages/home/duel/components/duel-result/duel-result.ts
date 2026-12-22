import { Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { DuelSession } from '../../../../../../services/duel-session';
import { MatchEndReason, MatchRewardDto } from '../../../../../../core/api/duel.models';
import { BattleScene, BattleSceneVariant } from '../../../../../../shared/battle-scene/battle-scene';
import { difficultyLabel } from '../../duel-format';

@Component({
  selector: 'app-duel-result',
  standalone: true,
  imports: [BattleScene],
  host: { id: 'duel-result' },
  templateUrl: './duel-result.html',
  styleUrl: './duel-result.css'
})
export class DuelResult {
  readonly session = inject(DuelSession);
  private readonly router = inject(Router);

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

  // Vitória e derrota viram a cena de embate; desistência e queda, a cena da bandeira branca.
  // Colocação, partida anulada e partida já encerrada continuam no cartão.
  readonly scene = computed<BattleSceneVariant | null>(() => {
    const reward = this.reward();
    if (!reward || (reward.result !== 'Victory' && reward.result !== 'Defeat')) return null;
    return reward.reason === 'Forfeit' || reward.reason === 'Disconnected' ? 'forfeit' : 'result';
  });

  readonly won = computed(() => this.reward()?.result === 'Victory');
  readonly score = computed<[number, number] | null>(() => {
    const reward = this.reward();
    const me = this.session.you();
    if (!reward || !me) return null;
    const theirs = Object.entries(reward.score).find(([id]) => id !== me)?.[1] ?? 0;
    return [reward.score[me] ?? 0, theirs];
  });

  // Duelo de guilda e torneio: sem selos de rating e sem bits.
  readonly myDelta = computed(() => (this.unranked() ? null : this.reward()?.ratingDelta ?? null));
  readonly opponentDelta = computed(() => (this.unranked() ? null : this.reward()?.opponentRatingDelta ?? null));
  readonly bits = computed(() => (this.session.kind() === 'Ranked' && this.reward()?.bitsCounted ? this.reward()!.bits : null));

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
