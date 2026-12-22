import { Component, inject } from '@angular/core';
import { BattleStateService } from '../../../../../../services/battle-state';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

@Component({
  selector: 'app-tab-objective',
  standalone: true,
  imports: [PxIcon],
  templateUrl: './tab-objective.html',
  styleUrl: './tab-objective.css'
})
export class TabObjective {
  battleState = inject(BattleStateService);
}