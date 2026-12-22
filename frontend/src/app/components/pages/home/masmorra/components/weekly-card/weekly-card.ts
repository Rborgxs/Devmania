import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { QuestSummary } from '../../../../../../core/api/api.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

// Imagem de fundo do desafio semanal: troque aqui quando o desafio tiver arte própria.
export const WEEKLY_IMAGE = '/assets/backgrounds/bg_desafio.jpeg';

@Component({
  selector: 'app-weekly-card',
  standalone: true,
  imports: [RouterLink, PxIcon],
  templateUrl: './weekly-card.html',
  styleUrl: './weekly-card.css'
})
export class WeeklyCard {
  readonly weekly = input.required<QuestSummary | null>();
  readonly image = input(WEEKLY_IMAGE);

  readonly level = computed(() => this.weekly()?.dayLevel ?? 1);
  // As 7 barrinhas do nível da semana: preenchidas até o de hoje.
  readonly bars = computed(() => Array.from({ length: 7 }, (_, i) => i < this.level()));
}
