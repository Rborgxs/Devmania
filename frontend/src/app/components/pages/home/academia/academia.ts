import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AcademyApi } from '../../../../core/api/academy-api';
import { AcademyOverview, PlayerStats } from '../../../../core/api/academy.models';
import { MentorApi } from '../../../../core/api/mentor-api';
import { Topic } from '../../../../core/api/mentor.models';
import { toApiError } from '../../../../core/api/api-error';
import { BuildingShell } from '../../../../shared/building-shell/building-shell';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { AcademyPerformance } from './components/academy-performance/academy-performance';
import { AcademyConfig } from './components/academy-config/academy-config';
import { LoadingScreen } from '../../../../shared/loading-screen/loading-screen';
import {
  SORT_LABEL, TopicCard, TopicFilter, TopicSort, filterTopics, sortTopics, topicCards, weakestTopic
} from './academia.logic';

export type BuildingMode = 'map' | 'route';

const FILTERS: { id: TopicFilter; label: string }[] = [
  { id: 'all', label: 'Todos' },
  { id: 'recommended', label: 'Recomendados' },
  { id: 'weak', label: 'Mais fracos' },
  { id: 'never', label: 'Nunca treinados' }
];

// Academia: escolher o assunto (tela 1) e configurar o treino (tela 2), com o desempenho ao lado.
@Component({
  selector: 'app-academia',
  standalone: true,
  imports: [LoadingScreen, BuildingShell, PxIcon, AcademyPerformance, AcademyConfig],
  host: { id: 'academia' },
  templateUrl: './academia.html',
  styleUrl: './academia.css'
})
export class Academia implements OnInit {
  readonly mode = input<BuildingMode>('route');
  readonly closed = output<void>();

  private readonly api = inject(AcademyApi);
  private readonly mentor = inject(MentorApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly overview = signal<AcademyOverview | null>(null);
  readonly stats = signal<PlayerStats | null>(null);
  readonly error = signal<string | null>(null);
  readonly mentorTopics = signal<Topic[]>([]);

  readonly query = signal('');
  readonly sort = signal<TopicSort>('complexity-asc');
  readonly filter = signal<TopicFilter>('all');
  readonly sortOpen = signal(false);
  readonly selected = signal<Topic | null>(null);

  readonly filters = FILTERS;
  readonly sorts = Object.entries(SORT_LABEL) as [TopicSort, string][];
  readonly sortLabel = SORT_LABEL;

  readonly cards = computed(() => topicCards(this.overview()?.topics ?? [], this.stats()?.topics ?? []));
  readonly weakest = computed(() => weakestTopic(this.cards()));
  readonly recommended = computed(() => {
    const set = new Set<Topic>(this.mentorTopics());
    const weak = this.weakest();
    if (weak) set.add(weak);
    return set;
  });
  readonly visible = computed(() => sortTopics(filterTopics(this.cards(), this.query(), this.filter(), this.recommended()), this.sort()));
  readonly card = computed(() => this.cards().find(c => c.topic === this.selected()) ?? null);
  readonly credits = computed(() => this.overview()?.freeCredits.length ?? 0);

  readonly speech = computed(() => {
    const card = this.card();
    if (!card) return 'Bem-vindo à Academia! Escolha um treino. Marquei o que eu acho que você mais precisa.';
    if (card.topic === this.weakest() && this.credits() > 0) {
      return `${card.label} anda difícil, não é? Use o treino grátis que eu te dei!`;
    }
    return `Bom treino de ${card.label}! Escolha a dificuldade e quantas questões.`;
  });

  ngOnInit(): void {
    const preset = this.route.snapshot.queryParamMap.get('assunto') as Topic | null;
    if (preset) this.selected.set(preset);
    this.load();
  }

  load(): void {
    this.error.set(null);
    this.api.overview().subscribe({
      next: overview => this.overview.set(overview),
      error: err => this.error.set(toApiError(err).message)
    });
    this.api.stats().subscribe({ next: stats => this.stats.set(stats), error: () => this.stats.set(null) });
    this.mentor.today().subscribe({
      next: today => this.mentorTopics.set(today.advice.map(a => a.topic).filter((t): t is Topic => t !== null)),
      error: () => this.mentorTopics.set([])
    });
  }

  choose(card: TopicCard): void {
    this.selected.set(card.topic);
  }

  chooseSort(sort: TopicSort): void {
    this.sort.set(sort);
    this.sortOpen.set(false);
  }

  // No mapa, fecha a tela do prédio. Como página (/academia), vai para o mapa: o histórico pode ter um treino
  // logo antes, e voltar por ele reabriria o treino em vez de sair da Academia.
  back(): void {
    if (this.mode() === 'map') this.closed.emit();
    else void this.router.navigateByUrl('/mundo');
  }
}
