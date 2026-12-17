import { Component, inject } from '@angular/core';
import { BattleStateService, InfoTab } from '../../../../../services/battle-state';
import { TabObjective } from './tab-objective/tab-objective';
import { TabTests } from './tab-tests/tab-tests';
import { TabResults } from './tab-results/tab-results';
import { TabMentorChat } from './tab-mentor-chat/tab-mentor-chat';

@Component({
  selector: 'app-info-panel',
  standalone: true,
  imports: [TabObjective, TabTests, TabResults, TabMentorChat],
  host: { id: 'info-panel' },
  templateUrl: './info-panel.html',
  styleUrl: './info-panel.css'
})
export class InfoPanel {
  battleState = inject(BattleStateService);

  readonly tabs: { id: InfoTab; label: string }[] = [
    { id: 'objetivo', label: 'Objetivo' },
    { id: 'testes', label: 'Testes' },
    { id: 'resultados', label: 'Resultados' },
    { id: 'mentor', label: 'Mestre' }
  ];
}
