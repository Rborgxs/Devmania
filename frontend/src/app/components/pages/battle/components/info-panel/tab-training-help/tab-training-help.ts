import { Component, PLATFORM_ID, computed, effect, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { BattleStateService } from '../../../../../../services/battle-state';
import { SoundService } from '../../../../../../services/sfx';

export const HINT_STEPS = ['Função', 'Estrutura', 'Esqueleto'] as const;
export const HELP_STORAGE_PREFIX = 'devmania:treino-ajuda:';

// Ajuda do treino: até 3 orientações por questão, pedidas uma de cada vez
// (1ª a função ou método, 2ª a estrutura, 3ª o esqueleto). Grátis; o que foi aberto fica nesta aba do navegador.
@Component({
  selector: 'app-tab-training-help',
  standalone: true,
  templateUrl: './tab-training-help.html',
  styleUrl: './tab-training-help.css'
})
export class TabTrainingHelp {
  private readonly battleState = inject(BattleStateService);
  private readonly sound = inject(SoundService);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly steps = HINT_STEPS;
  readonly item = computed(() => {
    const session = this.battleState.training();
    return session?.items.find(i => i.order === this.battleState.trainingOrder()) ?? null;
  });
  readonly hints = computed(() => this.item()?.hints ?? []);
  private readonly key = computed(() => {
    const session = this.battleState.training();
    return session ? `${HELP_STORAGE_PREFIX}${session.id}:${this.battleState.trainingOrder()}` : null;
  });

  // Quantas orientações desta questão já foram abertas.
  readonly revealed = signal(0);
  readonly shown = computed(() => this.hints().slice(0, this.revealed()));
  readonly canAsk = computed(() => this.revealed() < Math.min(HINT_STEPS.length, this.hints().length));

  constructor() {
    // Trocou de questão (ou recarregou): relê o que já tinha sido aberto nela.
    effect(() => {
      const key = this.key();
      let saved = 0;
      if (this.browser && key) {
        try {
          saved = Number(sessionStorage.getItem(key) ?? 0) || 0;
        } catch {
          saved = 0;
        }
      }
      this.revealed.set(saved);
    });
  }

  ask(): void {
    if (!this.canAsk()) return;
    const next = this.revealed() + 1;
    this.revealed.set(next);
    this.sound.play('open');
    const key = this.key();
    if (this.browser && key) {
      try {
        sessionStorage.setItem(key, String(next));
      } catch {
        // Modo privado: vale só enquanto a tela estiver aberta.
      }
    }
  }

  isCode(index: number): boolean {
    return index === 2;
  }
}
