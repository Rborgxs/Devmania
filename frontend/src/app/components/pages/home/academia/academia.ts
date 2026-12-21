import { Component, OnInit, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ChartComponent } from 'ng-apexcharts';
import { AcademyApi } from '../../../../core/api/academy-api';
import { AcademyOverview, FreeCredit, PlayerStats } from '../../../../core/api/academy.models';
import { Difficulty } from '../../../../core/api/api.models';
import { Topic } from '../../../../core/api/mentor.models';
import { toApiError } from '../../../../core/api/api-error';
import { WalletService } from '../../../../services/wallet';

const DIFFICULTY_LABEL: Record<Difficulty, string> = { Easy: 'Fácil', Medium: 'Médio', Hard: 'Difícil' };
const TOPICS: Topic[] = ['Arrays', 'Strings', 'Objects', 'StacksQueues', 'Recursion', 'Math'];

const CHART_TEXT = '#e9da9c';
const CHART_GRID = '#6d4a27';

@Component({
  selector: 'app-academia',
  standalone: true,
  imports: [RouterLink, ChartComponent],
  host: { id: 'academia' },
  templateUrl: './academia.html',
  styleUrl: './academia.css'
})
export class Academia implements OnInit {
  private readonly api = inject(AcademyApi);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  readonly wallet = inject(WalletService);
  readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly overview = signal<AcademyOverview | null>(null);
  readonly stats = signal<PlayerStats | null>(null);
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);

  readonly topic = signal<Topic>('Arrays');
  readonly difficulty = signal<Difficulty>('Easy');
  readonly count = signal(1);
  readonly creditTopic = signal<Topic>('Arrays');

  readonly difficulties: Difficulty[] = ['Easy', 'Medium', 'Hard'];
  readonly difficultyLabel = DIFFICULTY_LABEL;

  readonly price = computed(() => {
    const per = this.overview()?.prices.find(p => p.difficulty === this.difficulty())?.pricePerQuestion ?? 0;
    return per * this.count();
  });

  readonly canBuy = computed(() => !this.busy() && this.available() >= this.count() && this.wallet.hasEnough(this.price()));

  readonly available = computed(() => {
    const t = this.overview()?.topics.find(x => x.topic === this.topic());
    if (!t) return 0;
    return this.difficulty() === 'Easy' ? t.easy : this.difficulty() === 'Medium' ? t.medium : t.hard;
  });

  // ---------- Gráficos ----------
  private readonly labels = computed(() => TOPICS.map(t => this.topicLabel(t)));

  readonly accuracySeries = computed(() => [{
    name: 'Acerto (%)',
    data: TOPICS.map(t => Math.round((this.stats()?.topics.find(s => s.topic === t)?.successRate ?? 0) * 100))
  }]);

  readonly timeSeries = computed(() => [{
    name: 'Tempo médio (min)',
    data: TOPICS.map(t => {
      const ms = this.stats()?.topics.find(s => s.topic === t)?.avgDurationMs ?? 0;
      return Math.round((ms / 60000) * 10) / 10;
    })
  }]);

  readonly dailySeries = computed(() => {
    const daily = this.stats()?.daily ?? [];
    return [
      { name: 'Envios', data: daily.map(d => d.attempts) },
      { name: 'Acertos', data: daily.map(d => d.successes) }
    ];
  });

  readonly dailyLabels = computed(() => (this.stats()?.daily ?? []).map(d => d.date.slice(8, 10) + '/' + d.date.slice(5, 7)));

  readonly radarChart = { type: 'radar' as const, height: 300, toolbar: { show: false }, foreColor: CHART_TEXT, fontFamily: 'inherit' };
  readonly barChart = { type: 'bar' as const, height: 260, toolbar: { show: false }, foreColor: CHART_TEXT, fontFamily: 'inherit' };
  readonly lineChart = { type: 'line' as const, height: 260, toolbar: { show: false }, foreColor: CHART_TEXT, fontFamily: 'inherit' };
  readonly colors = ['#ecb158', '#4caf7d'];
  readonly grid = { borderColor: CHART_GRID };
  readonly percentAxis = { min: 0, max: 100, tickAmount: 4 };
  readonly radarX = computed(() => ({ categories: this.labels() }));
  readonly dailyX = computed(() => ({ categories: this.dailyLabels(), tickAmount: 10 }));
  readonly stroke = { width: 2 };
  readonly tooltip = { theme: 'dark' };

  ngOnInit(): void {
    const preset = this.route.snapshot.queryParamMap.get('assunto') as Topic | null;
    if (preset && TOPICS.includes(preset)) {
      this.topic.set(preset);
      this.creditTopic.set(preset);
    }
    this.load();
  }

  load(): void {
    this.error.set(null);
    this.api.overview().subscribe({
      next: overview => this.overview.set(overview),
      error: err => this.error.set(toApiError(err).message)
    });
    this.api.stats().subscribe({
      next: stats => this.stats.set(stats),
      error: () => this.stats.set(null)
    });
  }

  topicLabel(topic: Topic): string {
    return this.overview()?.topics.find(t => t.topic === topic)?.label ?? topic;
  }

  pricePer(difficulty: Difficulty): number {
    return this.overview()?.prices.find(p => p.difficulty === difficulty)?.pricePerQuestion ?? 0;
  }

  buy(): void {
    if (!this.canBuy()) return;
    const price = this.price();
    this.start({ topic: this.topic(), difficulty: this.difficulty(), count: this.count() }, price);
  }

  useCredit(credit: FreeCredit): void {
    if (this.busy()) return;
    this.start({ topic: this.creditTopic(), freeCreditId: credit.id }, 0);
  }

  private start(request: Parameters<AcademyApi['start']>[0], price: number): void {
    this.busy.set(true);
    this.error.set(null);
    this.api.start(request).subscribe({
      next: session => {
        if (price > 0) {
          this.wallet.setBalance(this.wallet.coins() - price);
        }
        this.busy.set(false);
        void this.router.navigate(['/treino', session.id]);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.busy.set(false);
      }
    });
  }
}
