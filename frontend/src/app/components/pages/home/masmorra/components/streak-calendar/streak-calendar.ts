import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { PlayerApi } from '../../../../../../core/api/player-api';
import { StreakCalendarDto } from '../../../../../../core/api/api.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

const MONTHS = ['Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho', 'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro'];

export interface CalendarCell {
  day: number;
  date: string;
  active: boolean;
  today: boolean;
  rewarded: boolean;
  nextReward: boolean;
}

// "2026-12-05" sem passar por Date (sem fuso).
function iso(year: number, month: number, day: number): string {
  return `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
}

// Grade do mês: células vazias até o dia da semana do dia 1 (domingo primeiro).
export function buildCalendar(data: StreakCalendarDto): (CalendarCell | null)[] {
  const offset = new Date(Date.UTC(data.year, data.month - 1, 1)).getUTCDay();
  const days = new Date(Date.UTC(data.year, data.month, 0)).getUTCDate();
  const active = new Set(data.activeDays);
  const rewarded = new Set(data.rewardDays);

  const cells: (CalendarCell | null)[] = Array.from({ length: offset }, () => null);
  for (let day = 1; day <= days; day++) {
    const date = iso(data.year, data.month, day);
    cells.push({
      day,
      date,
      active: active.has(date),
      today: date === data.today,
      rewarded: rewarded.has(date),
      nextReward: date === data.nextRewardDate
    });
  }
  return cells;
}

@Component({
  selector: 'app-streak-calendar',
  standalone: true,
  imports: [PxIcon],
  templateUrl: './streak-calendar.html',
  styleUrl: './streak-calendar.css'
})
export class StreakCalendar implements OnInit {
  private readonly api = inject(PlayerApi);

  readonly weekdays = ['D', 'S', 'T', 'Q', 'Q', 'S', 'S'];
  readonly data = signal<StreakCalendarDto | null>(null);
  readonly failed = signal(false);

  readonly cells = computed(() => {
    const data = this.data();
    return data ? buildCalendar(data) : [];
  });
  readonly monthLabel = computed(() => {
    const data = this.data();
    return data ? `${MONTHS[data.month - 1]} ${data.year}` : '';
  });
  readonly nextLabel = computed(() => {
    const data = this.data();
    if (!data) return '';
    const [, mm, dd] = data.nextRewardDate.split('-');
    return `${dd}/${mm}`;
  });

  ngOnInit(): void {
    this.api.streak().subscribe({
      next: data => this.data.set(data),
      error: () => this.failed.set(true)
    });
  }

  cellLabel(cell: CalendarCell): string {
    const parts = [`Dia ${cell.day}`];
    if (cell.today) parts.push('hoje');
    if (cell.active) parts.push('na sequência');
    if (cell.rewarded) parts.push('recompensa recebida');
    if (cell.nextReward) parts.push('próxima recompensa');
    return parts.join(', ');
  }
}
