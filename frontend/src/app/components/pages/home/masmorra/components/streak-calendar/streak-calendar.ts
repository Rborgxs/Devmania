import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { forkJoin, of } from 'rxjs';
import { PlayerApi } from '../../../../../../core/api/player-api';
import { StreakCalendarDto } from '../../../../../../core/api/api.models';
import { GameIcon } from '../../../../../../shared/game-icon/game-icon';

const WEEKDAYS = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];

export interface WeekCell {
  day: number;
  date: string;
  weekday: string;
  active: boolean;
  today: boolean;
  rewarded: boolean;
  nextReward: boolean;
}

// "2026-12-05" sem fuso.
function isoOf(date: Date): string {
  return date.toISOString().slice(0, 10);
}

function parse(iso: string): Date {
  const [y, m, d] = iso.split('-').map(Number);
  return new Date(Date.UTC(y, m - 1, d));
}

// Os 7 dias, de domingo a sábado, da semana de hoje.
export function weekDates(today: string): string[] {
  const start = parse(today);
  start.setUTCDate(start.getUTCDate() - start.getUTCDay());
  return Array.from({ length: 7 }, (_, i) => {
    const day = new Date(start);
    day.setUTCDate(start.getUTCDate() + i);
    return isoOf(day);
  });
}

// Mês (ano, mês) que a semana de hoje toca fora do mês do calendário, se houver.
export function otherMonth(data: StreakCalendarDto): { year: number; month: number } | null {
  const outside = weekDates(data.today).find(d => !d.startsWith(`${data.year}-${String(data.month).padStart(2, '0')}`));
  if (!outside) return null;
  const [y, m] = outside.split('-').map(Number);
  return { year: y, month: m };
}

export function buildWeek(data: StreakCalendarDto, extra: StreakCalendarDto | null = null): WeekCell[] {
  const active = new Set([...data.activeDays, ...(extra?.activeDays ?? [])]);
  const rewarded = new Set([...data.rewardDays, ...(extra?.rewardDays ?? [])]);
  return weekDates(data.today).map((date, i) => ({
    day: Number(date.slice(8)),
    date,
    weekday: WEEKDAYS[i],
    active: active.has(date),
    today: date === data.today,
    rewarded: rewarded.has(date),
    nextReward: date === data.nextRewardDate
  }));
}

// Ofensiva da semana: 7 dias com os feitos, hoje em destaque e a próxima recompensa.
@Component({
  selector: 'app-streak-calendar',
  standalone: true,
  imports: [GameIcon],
  templateUrl: './streak-calendar.html',
  styleUrl: './streak-calendar.css'
})
export class StreakCalendar implements OnInit {
  private readonly api = inject(PlayerApi);

  readonly data = signal<StreakCalendarDto | null>(null);
  private readonly extra = signal<StreakCalendarDto | null>(null);
  readonly failed = signal(false);

  readonly cells = computed(() => {
    const data = this.data();
    return data ? buildWeek(data, this.extra()) : [];
  });

  readonly nextLabel = computed(() => {
    const data = this.data();
    if (!data) return '';
    const [, mm, dd] = data.nextRewardDate.split('-');
    return `${dd}/${mm}`;
  });

  ngOnInit(): void {
    this.api.streak().subscribe({
      next: data => {
        const other = otherMonth(data);
        // A semana cruza dois meses: busca o outro para juntar os dias feitos.
        forkJoin([of(data), other ? this.api.streak(other.year, other.month) : of(null)]).subscribe({
          next: ([main, extra]) => {
            this.extra.set(extra);
            this.data.set(main);
          },
          error: () => this.data.set(data)
        });
      },
      error: () => this.failed.set(true)
    });
  }

  cellLabel(cell: WeekCell): string {
    const parts = [`${cell.weekday}, dia ${cell.day}`];
    if (cell.today) parts.push('hoje');
    if (cell.active) parts.push('feito');
    if (cell.rewarded) parts.push('recompensa recebida');
    if (cell.nextReward) parts.push('próxima recompensa');
    return parts.join(', ');
  }
}
