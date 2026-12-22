import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { StreakCalendar, buildCalendar } from './streak-calendar';
import { StreakCalendarDto } from '../../../../../../core/api/api.models';

const DECEMBER: StreakCalendarDto = {
  year: 2026, month: 12, today: '2026-12-22', current: 12, best: 27,
  activeDays: Array.from({ length: 12 }, (_, i) => `2026-12-${String(11 + i).padStart(2, '0')}`),
  rewardDays: ['2026-12-17'], nextRewardDate: '2026-12-24', rewardGold: 20
};

describe('StreakCalendar', () => {
  it('starts the grid on the right weekday (01/12/2026 is a Tuesday)', () => {
    const cells = buildCalendar(DECEMBER);
    expect(cells.slice(0, 2)).toEqual([null, null]);
    expect(cells[2]!.day).toBe(1);
    expect(cells.filter(c => c !== null).length).toBe(31);
  });

  it('marks the streak, today, the paid reward and the next chest', () => {
    TestBed.configureTestingModule({ imports: [StreakCalendar] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(StreakCalendar);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/players/me/streak')).flush(DECEMBER);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const day = (date: string) => el.querySelector<HTMLElement>(`[data-date="${date}"]`)!;

    expect(el.querySelector('.streak__days')!.textContent!.trim()).toBe('12 dias seguidos');
    expect(el.querySelector('.streak__month')!.textContent!.trim()).toBe('Dezembro 2026');
    expect(el.querySelectorAll('.day--active').length).toBe(12);
    expect(day('2026-12-10').classList.contains('day--active')).toBe(false);
    expect(day('2026-12-22').classList.contains('day--today')).toBe(true);
    expect(day('2026-12-17').querySelector('.day__check')).not.toBeNull();
    expect(day('2026-12-24').classList.contains('day--next')).toBe(true);
    expect(day('2026-12-24').querySelector('.day__chest')).not.toBeNull();
    expect(day('2026-12-24').getAttribute('aria-label')).toContain('próxima recompensa');
    expect(el.querySelector('.streak__next')!.textContent).toContain('Próxima recompensa: 24/12 · +20 de ouro');
  });
});
