import { Component, computed, inject } from '@angular/core';
import { TabObjective } from './tab-objective/tab-objective';
import { TabTests } from './tab-tests/tab-tests';
import { TabMentorChat } from './tab-mentor-chat/tab-mentor-chat';
import { TabFiles } from './tab-files/tab-files';
import { TabTrainingHelp } from './tab-training-help/tab-training-help';
import { BattleStateService, InfoTab } from '../../../../../services/battle-state';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';

// Painel de pergaminho com as abas Problema, Pasta, Testes e Chat.
@Component({
  selector: 'app-info-panel',
  standalone: true,
  imports: [TabObjective, TabTests, TabMentorChat, TabFiles, TabTrainingHelp, PxIcon],
  host: { id: 'info-panel' },
  templateUrl: './info-panel.html',
  styleUrl: './info-panel.css'
})
export class InfoPanel {
  readonly battleState = inject(BattleStateService);

  // No treino, o Chat vira "Ajuda" (as 3 orientações da questão).
  readonly tabs = computed<{ id: InfoTab; label: string; icon: string }[]>(() => [
    { id: 'problema', label: 'Problema', icon: 'doc' },
    { id: 'pasta', label: 'Pasta', icon: 'folder' },
    { id: 'testes', label: 'Testes', icon: 'flask' },
    { id: 'chat', label: this.battleState.training() ? 'Ajuda' : 'Chat', icon: 'chat' }
  ]);
}
