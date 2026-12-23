import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { PracticeApi } from '../../../../core/api/practice-api';
import { MentorApi } from '../../../../core/api/mentor-api';
import { MentorToday } from '../../../../core/api/mentor.models';
import { QuestSummary, TodayResponse } from '../../../../core/api/api.models';
import { toApiError } from '../../../../core/api/api-error';
import { AuthService } from '../../../../services/auth';
import { QuestCarousel } from './components/quest-carousel/quest-carousel';
import { WeeklyCard } from './components/weekly-card/weekly-card';
import { MentorAdvice } from './components/mentor-advice/mentor-advice';
import { StreakCalendar } from './components/streak-calendar/streak-calendar';
import { LoadingScreen } from '../../../../shared/loading-screen/loading-screen';

// Home: quests do dia e desafio semanal à esquerda; conselho do mestre e ofensiva à direita.
// Cada painel carrega sozinho: um erro no mestre não derruba as quests.
@Component({
  selector: 'app-masmorra',
  standalone: true,
  imports: [LoadingScreen, QuestCarousel, WeeklyCard, MentorAdvice, StreakCalendar],
  host: { id: 'masmorra' },
  templateUrl: './masmorra.html',
  styleUrl: './masmorra.css'
})
export class Masmorra implements OnInit {
  private readonly practice = inject(PracticeApi);
  private readonly mentor = inject(MentorApi);
  private readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly today = signal<TodayResponse | null>(null);
  readonly mentorToday = signal<MentorToday | null>(null);

  readonly daily = computed<QuestSummary[]>(() => this.today()?.daily ?? []);
  readonly weekly = computed<QuestSummary | null>(() => this.today()?.weekly ?? null);
  readonly masterName = computed(() => this.auth.player()?.master?.name ?? 'Mestre');
  readonly masterImage = computed(() => this.auth.player()?.master?.imageUrl ?? null);

  ngOnInit(): void {
    this.load();
    this.mentor.today().subscribe({
      next: today => this.mentorToday.set(today),
      error: () => this.mentorToday.set(null)
    });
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
}
