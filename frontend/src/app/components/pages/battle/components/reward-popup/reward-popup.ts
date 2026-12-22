import { Component, ElementRef, HostListener, computed, effect, inject, untracked, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { BattleStateService } from '../../../../../services/battle-state';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';
import { SoundService } from '../../../../../services/sfx';

// Pop-up de quest concluída: ouro (só na primeira vez) e o tempo final. Fechar leva às soluções.
@Component({
  selector: 'app-reward-popup',
  standalone: true,
  imports: [PxIcon],
  templateUrl: './reward-popup.html',
  styleUrl: './reward-popup.css'
})
export class RewardPopup {
  readonly battleState = inject(BattleStateService);
  private readonly router = inject(Router);
  private readonly sound = inject(SoundService);
  private readonly dialog = viewChild<ElementRef<HTMLElement>>('dialog');

  // Só nas quests: o treino da Academia continua com o próprio fluxo.
  readonly open = computed(() => this.battleState.submitPhase() === 'victory' && !this.battleState.training() && this.battleState.lastSubmit()?.passed === true);
  readonly gold = computed(() => this.battleState.lastSubmit()?.reward?.gold ?? 0);
  readonly firstTime = computed(() => this.battleState.lastSubmit()?.reward != null);
  readonly time = computed(() => {
    const submit = this.battleState.lastSubmit();
    const seconds = submit?.reward?.durationSeconds ?? submit?.finalDurationSeconds ?? this.battleState.elapsedSeconds();
    return `${Math.floor(seconds / 60).toString().padStart(2, '0')}:${(seconds % 60).toString().padStart(2, '0')}`;
  });

  constructor() {
    // Foco no diálogo ao abrir, para o Esc e o leitor de tela.
    effect(() => {
      if (this.open()) queueMicrotask(() => this.dialog()?.nativeElement.focus());
    });
    // Quest concluída: o som de recompensa (uma vez por abertura).
    effect(() => {
      if (this.open()) untracked(() => this.sound.play('reward'));
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.open()) this.continue();
  }

  continue(): void {
    const quest = this.battleState.quest();
    this.battleState.setSubmitPhase('idle');
    if (quest) void this.router.navigate(['/quests', quest.id, 'solucoes']);
  }
}
