import { Component, HostListener, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { BattleStateService, DIFFICULTY_ORDER, LANGUAGE_LABELS, LANGUAGE_SHORT } from '../../../../../services/battle-state';
import { WalletService } from '../../../../../services/wallet';
import { Difficulty, ProgrammingLanguage } from '../../../../../core/api/api.models';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';

const DIFFICULTY_LABEL: Record<Difficulty, string> = { Easy: 'FÁCIL', Medium: 'MÉDIO', Hard: 'DIFÍCIL' };
const DIFFICULTY_LEVEL: Record<Difficulty, string> = { Easy: 'easy', Medium: 'medium', Hard: 'hard' };

// Header da Prática: voltar, dificuldade (com setas), cronômetro, linguagem e saldos.
@Component({
  selector: 'app-battle-navbar',
  standalone: true,
  imports: [PxIcon],
  host: { id: 'battle-navbar' },
  templateUrl: './battle-navbar.html',
  styleUrl: './battle-navbar.css'
})
export class BattleNavbar {
  readonly battleState = inject(BattleStateService);
  readonly wallet = inject(WalletService);
  private readonly router = inject(Router);

  readonly languageLabels = LANGUAGE_LABELS;
  readonly languageShort = LANGUAGE_SHORT;
  readonly languageMenuOpen = signal(false);

  // Diária: as setas trocam de dificuldade. Semanal: só o rótulo. Treino: as setas trocam de questão.
  readonly mode = computed<'daily' | 'weekly' | 'training'>(() =>
    this.battleState.training() ? 'training' : this.battleState.isWeeklyChallenge() ? 'weekly' : 'daily');

  readonly label = computed(() => {
    const quest = this.battleState.quest();
    if (!quest) return '';
    const training = this.battleState.training();
    if (training) return `TREINO · ${this.battleState.trainingOrder()}/${training.questionCount}`;
    if (quest.kind === 'Weekly') return `SEMANAL · NÍVEL ${quest.dayLevel}`;
    return DIFFICULTY_LABEL[quest.difficulty ?? 'Easy'];
  });

  readonly level = computed(() => {
    const quest = this.battleState.quest();
    if (!quest || quest.kind === 'Weekly') return 'weekly';
    return DIFFICULTY_LEVEL[quest.difficulty ?? 'Easy'];
  });

  private readonly index = computed(() => {
    if (this.mode() === 'training') return this.battleState.trainingOrder() - 1;
    return DIFFICULTY_ORDER.indexOf(this.battleState.quest()?.difficulty ?? 'Easy');
  });

  private readonly lastIndex = computed(() =>
    this.mode() === 'training' ? (this.battleState.training()?.questionCount ?? 1) - 1 : DIFFICULTY_ORDER.length - 1);

  readonly canPrev = computed(() => this.index() > 0 && this.targetOf(this.index() - 1) !== null);
  readonly canNext = computed(() => this.index() < this.lastIndex() && this.targetOf(this.index() + 1) !== null);

  readonly timer = computed(() => {
    const total = this.battleState.elapsedSeconds();
    const minutes = Math.floor(total / 60).toString().padStart(2, '0');
    const seconds = (total % 60).toString().padStart(2, '0');
    return `${minutes}:${seconds}`;
  });

  readonly gold = computed(() => this.wallet.coins().toLocaleString('pt-BR'));
  readonly jewels = computed(() => this.wallet.jewels().toLocaleString('pt-BR'));

  prev(): void {
    this.go(this.index() - 1);
  }

  next(): void {
    this.go(this.index() + 1);
  }

  toggleLanguageMenu(): void {
    this.languageMenuOpen.update(open => !open);
  }

  chooseLanguage(language: ProgrammingLanguage): void {
    this.languageMenuOpen.set(false);
    this.battleState.setLanguage(language);
  }

  exitBattle(): void {
    this.router.navigateByUrl(this.battleState.training() ? '/academia' : '/masmorra');
  }

  @HostListener('document:keydown.escape')
  closeMenu(): void {
    this.languageMenuOpen.set(false);
  }

  private targetOf(index: number): number | null {
    if (this.mode() === 'training') return index + 1;
    if (this.mode() !== 'daily') return null;
    return this.battleState.dailyByDifficulty().get(DIFFICULTY_ORDER[index]) ?? null;
  }

  // Trocar de dificuldade congela o cronômetro desta quest; voltar continua de onde parou.
  private go(index: number): void {
    const target = this.targetOf(index);
    if (target === null) return;
    if (this.mode() === 'training') {
      this.battleState.selectTrainingItem(target);
      return;
    }
    this.battleState.pause();
    void this.router.navigate(['/batalha', target]);
  }
}
