import { Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { BattleStateService, LANGUAGE_LABELS } from '../../../../../services/battle-state';
import { CodeExecutionService } from '../../../../../services/code-execution';
import { ProgrammingLanguage } from '../../../../../core/api/api.models';

const DIFFICULTY_LABEL = { Easy: 'Fácil', Medium: 'Médio', Hard: 'Difícil' } as const;
const DIFFICULTY_LEVEL = { Easy: 'facil', Medium: 'medio', Hard: 'dificil' } as const;

/** Barra superior da Prática: tipo da quest, cronômetro, troca de linguagem e os botões Rodar, Debug e Verificar. */
@Component({
  selector: 'app-battle-navbar',
  standalone: true,
  imports: [],
  host: { id: 'battle-navbar' },
  templateUrl: './battle-navbar.html',
  styleUrl: './battle-navbar.css'
})
export class BattleNavbar {
  battleState = inject(BattleStateService);
  private readonly codeExecution = inject(CodeExecutionService);
  private readonly router = inject(Router);

  readonly languageLabels = LANGUAGE_LABELS;

  readonly questLabel = computed(() => {
    const quest = this.battleState.quest();
    if (!quest) return '';
    return quest.kind === 'Weekly'
      ? `Desafio semanal · nível ${quest.dayLevel}`
      : `Quest ${DIFFICULTY_LABEL[quest.difficulty ?? 'Easy']}`;
  });

  readonly questLevel = computed(() => {
    const quest = this.battleState.quest();
    return quest?.difficulty ? DIFFICULTY_LEVEL[quest.difficulty] : 'dificil';
  });

  readonly timer = computed(() => {
    const total = this.battleState.elapsedSeconds();
    const minutes = Math.floor(total / 60).toString().padStart(2, '0');
    const seconds = (total % 60).toString().padStart(2, '0');
    return `${minutes}:${seconds}`;
  });

  readonly canAct = computed(() => {
    const quest = this.battleState.quest();
    return quest !== null && quest.playable;
  });

  onLanguageChange(value: string): void {
    this.battleState.setLanguage(value as ProgrammingLanguage);
  }

  runTests(): void {
    this.codeExecution.runPublicTests();
  }

  debug(): void {
    this.codeExecution.runPublicTests(true);
  }

  submit(): void {
    this.codeExecution.submitHiddenTests();
  }

  exitBattle(): void {
    this.router.navigateByUrl('/masmorra');
  }
}
