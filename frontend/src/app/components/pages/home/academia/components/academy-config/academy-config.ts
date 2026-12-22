import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AcademyApi } from '../../../../../../core/api/academy-api';
import { AcademyOverview, StartTrainingRequest } from '../../../../../../core/api/academy.models';
import { Difficulty } from '../../../../../../core/api/api.models';
import { toApiError } from '../../../../../../core/api/api-error';
import { WalletService } from '../../../../../../services/wallet';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { PriceShortfall, formatPrice, shortfallTitle } from '../../../../../../shared/price/price';
import { DIFFICULTY_LABEL, TopicCard, trainingTotal } from '../../academia.logic';
import { SoundService } from '../../../../../../services/sfx';

// Tela 2 da Academia: dificuldade, quantidade, o treino grátis do mestre e o total.
@Component({
  selector: 'app-academy-config',
  standalone: true,
  imports: [PxIcon, PriceShortfall],
  templateUrl: './academy-config.html',
  styleUrl: './academy-config.css'
})
export class AcademyConfig {
  readonly card = input.required<TopicCard>();
  readonly overview = input.required<AcademyOverview>();
  readonly back = output<void>();
  readonly started = output<string>();

  private readonly api = inject(AcademyApi);
  private readonly router = inject(Router);
  readonly wallet = inject(WalletService);

  readonly difficulties: Difficulty[] = ['Easy', 'Medium', 'Hard'];
  readonly label = DIFFICULTY_LABEL;

  readonly difficulty = signal<Difficulty>('Medium');
  readonly count = signal(3);
  readonly useFree = signal(false);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  readonly credit = computed(() => this.overview().freeCredits[0] ?? null);

  constructor() {
    // Começa no que o servidor permite: a primeira quantidade válida e o grátis ligado se houver crédito.
    effect(() => {
      const counts = this.overview().allowedCounts;
      if (counts.length > 0 && !counts.includes(this.count())) this.count.set(counts.includes(3) ? 3 : counts[0]);
    });
    effect(() => {
      if (this.credit() && !this.touchedFree) this.setFree(true);
    });
  }

  private touchedFree = false;
  private readonly sound = inject(SoundService);

  pricePer(difficulty: Difficulty): number {
    return this.overview().prices.find(p => p.difficulty === difficulty)?.pricePerQuestion ?? 0;
  }

  readonly fullPrice = computed(() => this.pricePer(this.difficulty()) * this.count());
  readonly total = computed(() => trainingTotal(this.pricePer(this.difficulty()), this.count(), this.useFree()));
  readonly missing = computed(() => Math.max(0, this.total() - this.wallet.coins()));
  readonly coins = computed(() => this.wallet.coins());
  readonly priceLabel = computed(() => formatPrice(this.total()));
  readonly shortfall = computed(() => shortfallTitle(this.total(), this.wallet.coins()));

  readonly available = computed(() => {
    const topic = this.overview().topics.find(t => t.topic === this.card().topic);
    if (!topic) return 0;
    const d = this.difficulty();
    return d === 'Easy' ? topic.easy : d === 'Medium' ? topic.medium : topic.hard;
  });

  readonly canStart = computed(() => !this.busy() && this.missing() === 0 && this.available() >= this.count());

  // O treino grátis é de 1 questão na dificuldade do crédito: com ele ligado, as duas escolhas travam.
  setFree(on: boolean): void {
    const credit = this.credit();
    this.useFree.set(on && credit !== null);
    if (on && credit) {
      this.difficulty.set(credit.difficulty);
      this.count.set(1);
    }
  }

  toggleFree(): void {
    this.touchedFree = true;
    this.setFree(!this.useFree());
  }

  chooseDifficulty(d: Difficulty): void {
    if (!this.useFree()) this.difficulty.set(d);
  }

  chooseCount(n: number): void {
    if (!this.useFree()) this.count.set(n);
  }

  start(): void {
    if (!this.canStart()) return;
    const credit = this.credit();
    const request: StartTrainingRequest = this.useFree() && credit
      ? { topic: this.card().topic, freeCreditId: credit.id }
      : { topic: this.card().topic, difficulty: this.difficulty(), count: this.count() };
    const price = this.total();

    this.busy.set(true);
    this.error.set(null);
    this.api.start(request).subscribe({
      next: session => {
        if (price > 0) this.wallet.setBalance(this.wallet.coins() - price);
        this.sound.play(price > 0 ? 'buy' : 'click');
        this.busy.set(false);
        this.started.emit(session.id);
        void this.router.navigate(['/treino', session.id]);
      },
      error: err => {
        this.sound.play('error');
        this.error.set(toApiError(err).message);
        this.busy.set(false);
      }
    });
  }
}
