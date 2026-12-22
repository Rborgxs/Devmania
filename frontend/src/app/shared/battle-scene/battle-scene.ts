import { Component, PLATFORM_ID, computed, inject, input, output } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { SheetPreview } from '../sheet-preview/sheet-preview';
import { PxIcon } from '../px-icon/px-icon';

export type BattleSceneVariant = 'searching' | 'found' | 'result' | 'forfeit';
export type BattleSide = 'me' | 'opponent';

// Cena de embate estilo RPG clássico, sem texto: o oponente na faixa de cima (à direita), você na de baixo (à esquerda),
// e uma plaquinha de pergaminho com ícones e números entre as duas.
@Component({
  selector: 'app-battle-scene',
  standalone: true,
  imports: [SheetPreview, PxIcon],
  templateUrl: './battle-scene.html',
  styleUrl: './battle-scene.css'
})
export class BattleScene {
  readonly variant = input.required<BattleSceneVariant>();
  readonly mySkin = input<string | null>(null);
  readonly opponentSkin = input<string | null>(null);
  readonly winner = input<BattleSide | null>(null);
  readonly quitter = input<BattleSide | null>(null);
  readonly myDelta = input<number | null>(null);
  readonly opponentDelta = input<number | null>(null);
  readonly score = input<[number, number] | null>(null);
  readonly bits = input<number | null>(null);
  readonly gold = input<number | null>(null);
  readonly waited = input('00:00');

  readonly cancel = output<void>();
  readonly continue = output<void>();

  // Os personagens passam da faixa: a borda inclinada corta na cintura.
  readonly fighterHeight = isPlatformBrowser(inject(PLATFORM_ID)) ? Math.round(Math.max(360, window.innerHeight * 0.5)) : 450;

  readonly showOpponent = computed(() => this.variant() !== 'searching' && !!this.opponentSkin() && this.opponentSkin() !== 'silhueta');
  readonly showMe = computed(() => !!this.mySkin() && this.mySkin() !== 'silhueta');

  // Estado de cada faixa: viva, vencedora, perdedora (cinza) ou de quem desistiu (desbotada).
  readonly topState = computed(() => this.stateOf('opponent'));
  readonly bottomState = computed(() => this.stateOf('me'));

  readonly actionLabel = computed(() => (this.variant() === 'searching' ? 'Cancelar a busca' : 'Continuar'));

  seal(delta: number | null): string {
    return delta === null ? '' : `${Math.abs(delta)}`;
  }

  private stateOf(side: BattleSide): string {
    switch (this.variant()) {
      case 'searching':
        return side === 'opponent' ? 'unknown' : 'live';
      case 'found':
        return 'live';
      case 'result':
        return this.winner() === side ? 'winner' : 'loser';
      case 'forfeit':
        return this.quitter() === side ? 'quitter' : 'winner';
    }
  }
}
