import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { BattleNavbar } from './components/battle-navbar/battle-navbar';
import { InfoPanel } from './components/info-panel/info-panel';
import { CodeEditor } from './components/code-editor/code-editor';
import { Terminal } from './components/terminal/terminal';
import { SubmitFlow } from './components/submit-flow/submit-flow';
import { BattleStateService } from '../../../services/battle-state';

/** Tela da Prática para a quest diária (/batalha/:questId) e o desafio semanal (/desafio-semanal/:challengeId). */
@Component({
  selector: 'app-battle',
  standalone: true,
  imports: [BattleNavbar, InfoPanel, CodeEditor, Terminal, SubmitFlow],
  host: { id: 'battle' },
  templateUrl: './battle.html',
  styleUrl: './battle.css'
})
export class Battle implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  readonly battleState = inject(BattleStateService);

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      const id = Number(params.get('questId') ?? params.get('challengeId'));
      if (Number.isInteger(id) && id > 0) {
        this.battleState.load(id);
      } else {
        this.battleState.loadError.set('Quest não encontrada.');
      }
    });
  }

  ngOnDestroy(): void {
    this.battleState.stopClock();
  }
}
