import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Masmorra } from './masmorra';
import { TodayResponse } from '../../../../core/api/api.models';

const TODAY = {
  date: '2026-12-22',
  daily: [
    { id: 1, kind: 'Daily', difficulty: 'Medium', dayLevel: null, title: 'O mapa do tesouro', description: 'Caminho mais curto.', example: null, goldReward: 20, hintPrice: 5, completed: false }
  ],
  weekly: { id: 9, kind: 'Weekly', difficulty: null, dayLevel: 5, title: 'A ponte quebrada', description: 'Tábua por tábua.', example: null, goldReward: 50, hintPrice: 0, completed: false },
  week: []
} as unknown as TodayResponse;

describe('Masmorra', () => {
  let http: HttpTestingController;

  function render() {
    TestBed.configureTestingModule({ imports: [Masmorra] });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Masmorra);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('while loading, shows the walking-rooster loading screen instead of the text', () => {
    const { el } = render();
    const loading = el.querySelector('app-loading-screen')!;
    expect(loading.querySelector('.loading__label')!.textContent).toContain('Abrindo os portões da masmorra');
    expect((loading.querySelector('.loading__hero') as HTMLElement).style.backgroundImage).toContain('galo.png');
    http.match(r => r.url.endsWith('/quests/today')).forEach(r => r.flush(TODAY));
  });

  it('shows the quests, the weekly challenge with its 7 bars, the master and the streak', () => {
    const { fixture, el } = render();
    http.expectOne(r => r.url.endsWith('/quests/today')).flush(TODAY);
    http.expectOne(r => r.url.endsWith('/mentor/today')).flush({ date: '2026-12-22', masterName: 'Aldric', masterImageUrl: null, advice: [], freeTrainings: 0, topics: [] });
    fixture.detectChanges();

    expect(el.querySelector('.card__title')!.textContent!.trim()).toBe('O mapa do tesouro');
    expect(el.querySelector('.weekly__kicker')!.textContent).toContain('Nível 5 de 7');
    expect(el.querySelectorAll('.weekly__bar').length).toBe(7);
    expect(el.querySelectorAll('.weekly__bar--on').length).toBe(5);
    expect(el.querySelector('.weekly__gold')!.textContent).toContain('+50');
    expect(el.querySelector('.weekly__start')!.getAttribute('href')).toBe('/desafio-semanal/9');
    expect(el.querySelector('app-mentor-advice')).not.toBeNull();
    expect(el.querySelector('app-streak-calendar')).not.toBeNull();
  });

  it('keeps the master and the streak when the quests fail, and retries', () => {
    const { fixture, el } = render();
    http.expectOne(r => r.url.endsWith('/quests/today')).flush({ message: 'fora do ar' }, { status: 503, statusText: 'Erro' });
    fixture.detectChanges();

    expect(el.querySelector('[role="alert"]')).not.toBeNull();
    expect(el.querySelector('app-mentor-advice')).not.toBeNull();
    expect(el.querySelector('app-streak-calendar')).not.toBeNull();

    (el.querySelector('[role="alert"] button') as HTMLButtonElement).click();
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/quests/today')).flush(TODAY);
    fixture.detectChanges();
    expect(el.querySelector('.card__title')!.textContent!.trim()).toBe('O mapa do tesouro');
  });

  it('fits the screen: the page itself never scrolls', () => {
    const { el } = render();
    const page = el.querySelector('.masmorra') as HTMLElement;
    expect(getComputedStyle(page).overflow).toBe('hidden');
    expect(getComputedStyle(page).height).toBe('100%');
  });
});
