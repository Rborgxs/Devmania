import { Component, DestroyRef, OnDestroy, OnInit, PLATFORM_ID, computed, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { BattleNavbar } from './components/battle-navbar/battle-navbar';
import { InfoPanel } from './components/info-panel/info-panel';
import { CodeEditor } from './components/code-editor/code-editor';
import { Terminal } from './components/terminal/terminal';
import { SubmitFlow } from './components/submit-flow/submit-flow';
import { RewardPopup } from './components/reward-popup/reward-popup';
import { BattleStateService } from '../../../services/battle-state';
import { CodeExecutionService } from '../../../services/code-execution';
import { PxIcon } from '../../../shared/px-icon/px-icon';
import { SplitHandle } from '../../../shared/split-handle/split-handle';

// Tela da Prática (e do treino da Academia): header, pergaminho da quest, editor e Output.
@Component({
  selector: 'app-battle',
  standalone: true,
  imports: [SplitHandle, BattleNavbar, InfoPanel, CodeEditor, Terminal, SubmitFlow, RewardPopup, PxIcon],
  host: { id: 'battle' },
  templateUrl: './battle.html',
  styleUrl: './battle.css'
})
export class Battle implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly codeExecution = inject(CodeExecutionService);
  readonly battleState = inject(BattleStateService);

  readonly canAct = computed(() => this.battleState.quest()?.playable === true);

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      // Trocar de quest pela URL (setas de dificuldade): a anterior congela antes de abrir a nova.
      this.battleState.pause();
      const sessionId = params.get('sessionId');
      if (sessionId) {
        this.battleState.loadTraining(sessionId);
        return;
      }
      const id = Number(params.get('questId') ?? params.get('challengeId'));
      if (Number.isInteger(id) && id > 0) {
        this.battleState.load(id);
      } else {
        this.battleState.loadError.set('Quest não encontrada.');
      }
    });

    if (this.isBrowser) {
      // Fechar a aba também congela o cronômetro.
      const onHide = () => this.battleState.pause();
      window.addEventListener('pagehide', onHide);
      this.destroyRef.onDestroy(() => window.removeEventListener('pagehide', onHide));
    }
  }

  ngOnDestroy(): void {
    this.battleState.pause();
    this.battleState.stopClock();
  }

  test(): void {
    this.codeExecution.runPublicTests();
  }

  submit(): void {
    this.codeExecution.submitHiddenTests();
  }
}
