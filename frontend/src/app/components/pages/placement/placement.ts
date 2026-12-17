import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { DuelApi } from '../../../core/api/duel-api';
import { PlacementStatusDto } from '../../../core/api/duel.models';
import { toApiError } from '../../../core/api/api-error';
import { AuthService } from '../../../services/auth';
import { avatarSrc } from '../home/duel/duel-format';

/** Tabela da seção 5.2: desafios resolvidos → divisão inicial (o teto é Pedra 3). */
export const PLACEMENT_TABLE: { solved: string; points: number; division: string }[] = [
  { solved: 'Nenhum', points: 0, division: 'Madeira 4' },
  { solved: 'Fácil', points: 25, division: 'Madeira 3' },
  { solved: 'Médio', points: 50, division: 'Madeira 2' },
  { solved: 'Fácil e médio', points: 75, division: 'Madeira 1' },
  { solved: 'Difícil', points: 100, division: 'Pedra 4' },
  { solved: 'Fácil e difícil', points: 125, division: 'Pedra 4' },
  { solved: 'Médio e difícil', points: 150, division: 'Pedra 3' },
  { solved: 'Os três', points: 175, division: 'Pedra 3' }
];

/**
 * Colocação (seção 5.2): o mestre apresenta os 3 desafios (fácil 25, médio 50, difícil 100) e a
 * partida acontece na tela do duelo, contra a Sombra de Treino (PlacementBot). Define só a
 * divisão inicial; o rating continua em 500.
 */
@Component({
  selector: 'app-placement',
  standalone: true,
  imports: [RouterLink],
  host: { id: 'placement' },
  templateUrl: './placement.html',
  styleUrl: './placement.css'
})
export class Placement implements OnInit {
  private readonly api = inject(DuelApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly status = signal<PlacementStatusDto | null>(null);
  readonly loading = signal(true);
  readonly starting = signal(false);
  readonly error = signal<string | null>(null);

  readonly table = PLACEMENT_TABLE;
  readonly master = computed(() => this.auth.player()?.master ?? null);
  readonly masterAvatar = computed(() => avatarSrc(this.master()?.imageUrl ?? 'assets/characters/rei_hello.png'));
  readonly masterName = computed(() => this.master()?.name ?? 'Seu mestre');

  async ngOnInit(): Promise<void> {
    if (!this.auth.player()) {
      this.auth.refreshPlayer().subscribe({ error: () => undefined });
    }
    try {
      this.status.set(await firstValueFrom(this.api.placementStatus()));
    } catch (error) {
      this.error.set(toApiError(error).message);
    } finally {
      this.loading.set(false);
    }
  }

  async start(): Promise<void> {
    if (this.starting()) return;
    this.starting.set(true);
    this.error.set(null);
    try {
      const found = await firstValueFrom(this.api.startPlacement());
      await this.router.navigate(['/duelo', found.matchId]);
    } catch (error) {
      this.error.set(toApiError(error).message);
      this.starting.set(false);
    }
  }
}
