import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PracticeApi } from '../../../../core/api/practice-api';
import { MentorApi } from '../../../../core/api/mentor-api';
import { MentorToday } from '../../../../core/api/mentor.models';
import { Difficulty, QuestSummary, TodayResponse, WeekDay, WeekDayStatus } from '../../../../core/api/api.models';
import { toApiError } from '../../../../core/api/api-error';
import { AuthService } from '../../../../services/auth';
import { masterProfileSrc } from '../duel/duel-format';

type DifficultyLevel = 'facil' | 'medio' | 'dificil';

const LEVEL: Record<Difficulty, DifficultyLevel> = { Easy: 'facil', Medium: 'medio', Hard: 'dificil' };
const LABEL: Record<Difficulty, string> = { Easy: 'Fácil', Medium: 'Médio', Hard: 'Difícil' };
const IMAGE: Record<Difficulty, string> = {
  Easy: '/assets/backgrounds/bg_quest_3.jpeg',
  Medium: '/assets/backgrounds/bg_quest_2.jpeg',
  Hard: '/assets/backgrounds/bg_quest_1.jpeg'
};
const DAY_NAMES: Record<WeekDay['dayOfWeek'], string> = {
  Sunday: 'Domingo',
  Monday: 'Segunda',
  Tuesday: 'Terça',
  Wednesday: 'Quarta',
  Thursday: 'Quinta',
  Friday: 'Sexta',
  Saturday: 'Sábado'
};
const STATUS_LABEL: Record<WeekDayStatus, string> = {
  Completed: 'concluído',
  Available: 'disponível',
  Missed: 'perdido',
  Upcoming: 'em breve'
};

@Component({
  selector: 'app-masmorra',
  standalone: true,
  imports: [RouterLink],
  host: { id: 'masmorra' },
  templateUrl: './masmorra.html',
  styleUrl: './masmorra.css'
})
export class Masmorra implements OnInit {
  private readonly practice = inject(PracticeApi);
  private readonly auth = inject(AuthService);
  private readonly mentor = inject(MentorApi);

  readonly weeklyImage = '/assets/backgrounds/bg_desafio.jpeg';

  masterCardVisible = signal(true);
  historyModalOpen = signal(false);
  loading = signal(true);
  error = signal<string | null>(null);

  readonly today = signal<TodayResponse | null>(null);
  readonly dailyQuests = computed<QuestSummary[]>(() => this.today()?.daily ?? []);
  readonly weeklyChallenge = computed<QuestSummary | null>(() => this.today()?.weekly ?? null);
  readonly week = computed<WeekDay[]>(() => this.today()?.week ?? []);

  currentQuestIndex = signal(0);
  readonly currentQuest = computed<QuestSummary | null>(() => this.dailyQuests()[this.currentQuestIndex()] ?? null);

  // Retrato do mestre escolhido no cadastro.
  readonly masterAvatar = computed(() => masterProfileSrc(this.auth.player()?.master?.imageUrl));
  readonly masterName = computed(() => this.auth.player()?.master?.name ?? 'Mestre');

  // Conselhos do dia, montados pelo servidor a partir das estatísticas por assunto.
  readonly mentorToday = signal<MentorToday | null>(null);
  readonly advice = computed(() => this.mentorToday()?.advice ?? []);
  readonly freeTrainings = computed(() => this.mentorToday()?.freeTrainings ?? 0);

  readonly masterMessage = computed(() => {
    const pending = this.dailyQuests().find(q => !q.completed);
    if (!pending) {
      return 'Você venceu todas as quests de hoje! Volte amanhã para novos desafios.';
    }
    return `Hoje há uma Quest ${this.difficultyLabel(pending.difficulty)} esperando por você. Complete-a para ganhar ${pending.goldReward} moedas.`;
  });

  ngOnInit(): void {
    this.load();
    this.mentor.today().subscribe({
      next: today => this.mentorToday.set(today),
      error: () => this.mentorToday.set(null)
    });
  }

  linkPath(link: string): string {
    return link.split('?')[0];
  }

  linkQuery(link: string): Record<string, string> {
    const query = link.split('?')[1];
    return query ? Object.fromEntries(new URLSearchParams(query)) : {};
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.practice.today().subscribe({
      next: today => {
        this.today.set(today);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  prevQuest(): void {
    const count = this.dailyQuests().length;
    if (count === 0) return;
    this.currentQuestIndex.update(i => (i === 0 ? count - 1 : i - 1));
  }

  nextQuest(): void {
    const count = this.dailyQuests().length;
    if (count === 0) return;
    this.currentQuestIndex.update(i => (i === count - 1 ? 0 : i + 1));
  }

  goToQuest(index: number): void {
    this.currentQuestIndex.set(index);
  }

  hideMasterCard(): void {
    this.masterCardVisible.set(false);
  }

  openHistory(): void {
    this.historyModalOpen.set(true);
  }

  closeHistory(): void {
    this.historyModalOpen.set(false);
  }

  difficultyLabel(difficulty: Difficulty | null): string {
    return difficulty ? LABEL[difficulty] : '';
  }

  difficultyLevel(difficulty: Difficulty | null): DifficultyLevel | null {
    return difficulty ? LEVEL[difficulty] : null;
  }

  questImage(quest: QuestSummary): string {
    return quest.difficulty ? IMAGE[quest.difficulty] : this.weeklyImage;
  }

  dayName(day: WeekDay): string {
    return DAY_NAMES[day.dayOfWeek];
  }

  statusLabel(status: WeekDayStatus): string {
    return STATUS_LABEL[status];
  }
}
