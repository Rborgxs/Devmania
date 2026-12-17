import { Component, inject } from '@angular/core';
import { BattleStateService } from '../../../../../../services/battle-state';
import { TestResult } from '../../../../../../core/api/api.models';

@Component({
  selector: 'app-tab-results',
  standalone: true,
  imports: [],
  templateUrl: './tab-results.html',
  styleUrl: './tab-results.css'
})
export class TabResults {
  battleState = inject(BattleStateService);

  label(test: TestResult): string {
    return test.hidden ? `Teste ${test.order} (oculto)` : `Teste ${test.order}`;
  }
}
