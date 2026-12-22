import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { StreakCalendar, buildWeek, otherMonth, weekDates } from './streak-calendar';
import { StreakCalendarDto } from '../../../../../../core/api/api.models';

const DECEMBER: StreakCalendarDto = {
  year: 2026, month: 12, today: '2026-12-22', current: 12, best: 27,
  activeDays: Array.from({ length: 12 }, (_, i) => `2026-12-${String(11 + i).padStart(2, '0')}`),
  rewardDays: ['2026-12-21'], nextRewardDate: '2026-12-24', rewardGold: 20
};

describe('StreakCalendar', () => {
  it('builds the week from Sunday to Saturday (22/12/2026 is a Tuesday)', () => {
    expect(weekDates('2026-12-22')).toEqual(['2026-12-20', '2026-12-21', '2026-12-22', '2026-12-23', '2026-12-24', '2026-12-25', '2026-12-26']);
    const week = buildWeek(DECEMBER);
    expect(week.map(c => c.weekday)).toEqual(['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb']);
    expect(week.map(c => c.active)).toEqual([true, true, true, false, false, false, false]);
    expect(week[2].today).toBe(true);
    expect(week[4].nextReward).toBe(true);
    expect(otherMonth(DECEMBER)).toBeNull();
  });

  it('joins the other month when the week crosses it', () => {
    const january: StreakCalendarDto = { ...DECEMBER, year: 2027, month: 1, today: '2027-01-01', activeDays: ['2027-01-01'], rewardDays: [], nextRewardDate: '2027-01-03' };
    expect(otherMonth(january)).toEqual({ year: 2026, month: 12 });
    const week = buildWeek(january, { ...DECEMBER, activeDays: ['2026-12-30', '2026-12-31'] });
    expect(week[0].date).toBe('2026-12-27');
    expect(week.filter(c => c.active).map(c => c.date)).toEqual(['2026-12-30', '2026-12-31', '2027-01-01']);
  });

  it('shows 7 days with the done ones, today and the next reward', () => {
    TestBed.configureTestingModule({ imports: [StreakCalendar] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(StreakCalendar);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/players/me/streak')).flush(DECEMBER);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const day = (date: string) => el.querySelector<HTMLElement>(`[data-date="${date}"]`)!;

    expect(el.querySelectorAll('.day').length).toBe(7);
    expect(el.querySelector('.streak__days')!.textContent!.trim()).toBe('12 dias seguidos');
    expect(el.querySelectorAll('.day--active').length).toBe(3);
    expect(day('2026-12-22').classList.contains('day--today')).toBe(true);
    expect(day('2026-12-21').querySelector('.day__check')).not.toBeNull();
    expect(day('2026-12-24').classList.contains('day--next')).toBe(true);
    expect(day('2026-12-24').getAttribute('aria-label')).toContain('próxima recompensa');
    expect(el.querySelector('.streak__next')!.textContent).toContain('Próxima recompensa: 24/12 · +20 de ouro');
  });
});
