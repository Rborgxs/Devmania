import { TestBed } from '@angular/core/testing';
import { BattleNavbar } from './battle-navbar';
import { BattleStateService } from '../../../../../services/battle-state';
import { QuestDetail, TodayResponse } from '../../../../../core/api/api.models';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { TrainingSession } from '../../../../../core/api/academy.models';

function quest(overrides: Partial<QuestDetail>): QuestDetail {
  return {
    id: 2, kind: 'Daily', date: '2026-12-16', difficulty: 'Medium', dayLevel: null, title: 'Runas', description: '', rules: [],
    restrictions: [], examples: [], publicTests: [], hiddenTestCount: 0,
    starters: [{ language: 'JavaScript', functionName: 'f', starterCode: '' }], hints: [], goldReward: 20, playable: true,
    completed: false, startedAt: null, elapsedMs: 0, running: false, finalDurationMs: null, likes: 0, likedByMe: false, files: [],
    ...overrides
  };
}

const today: TodayResponse = {
  date: '2026-12-16',
  daily: [
    { id: 1, kind: 'Daily', difficulty: 'Easy', dayLevel: null, title: 'A', description: '', example: null, goldReward: 10, hintPrice: 3, completed: false },
    { id: 2, kind: 'Daily', difficulty: 'Medium', dayLevel: null, title: 'B', description: '', example: null, goldReward: 20, hintPrice: 5, completed: false },
    { id: 3, kind: 'Daily', difficulty: 'Hard', dayLevel: null, title: 'C', description: '', example: null, goldReward: 40, hintPrice: 10, completed: false }
  ],
  weekly: null,
  week: []
};

describe('BattleNavbar', () => {
  function setup(detail: QuestDetail) {
    const state = TestBed.inject(BattleStateService);
    state.quest.set(detail);
    state.today.set(today);
    const fixture = TestBed.createComponent(BattleNavbar);
    fixture.detectChanges();
    const [prev, next] = fixture.nativeElement.querySelectorAll('.header__difficulty button') as NodeListOf<HTMLButtonElement>;
    return { fixture, state, prev, next };
  }

  it('shows the difficulty without the quest name, between two arrows', () => {
    const { fixture, prev, next } = setup(quest({}));
    const level = fixture.nativeElement.querySelector('.header__level') as HTMLElement;
    expect(level.textContent?.trim()).toBe('MÉDIO');
    expect(fixture.nativeElement.textContent).not.toContain('Runas');
    expect(prev.disabled).toBe(false);
    expect(next.disabled).toBe(false);
  });

  it('disables ◀ on Easy and ▶ on Hard', () => {
    expect(setup(quest({ id: 1, difficulty: 'Easy' })).prev.disabled).toBe(true);
    TestBed.resetTestingModule();
    expect(setup(quest({ id: 3, difficulty: 'Hard' })).next.disabled).toBe(true);
  });

  it('weekly challenge: label with the level, no arrows', () => {
    const { fixture } = setup(quest({ kind: 'Weekly', difficulty: null, dayLevel: 4 }));
    expect((fixture.nativeElement.querySelector('.header__level') as HTMLElement).textContent?.trim()).toBe('SEMANAL · NÍVEL 4');
    expect(fixture.nativeElement.querySelectorAll('.header__difficulty button').length).toBe(0);
  });

  it('the eye hides the timer without stopping it', () => {
    localStorage.clear();
    const { fixture, state } = setup(quest({}));
    const eye = fixture.nativeElement.querySelector('.header__eye') as HTMLButtonElement;
    eye.click();
    fixture.detectChanges();
    expect(state.timerHidden()).toBe(true);
    expect((fixture.nativeElement.querySelector('.header__time') as HTMLElement).textContent?.trim()).toBe('--:--');
    expect(eye.getAttribute('aria-label')).toBe('Mostrar o cronômetro');
  });

  it('Voltar in the middle of a training asks first; confirming abandons it (not counted) and goes back to the Academia start in the map, replacing the training in the history', () => {
    const state = TestBed.inject(BattleStateService);
    state.quest.set(quest({}));
    state.training.set({ id: 's9', questionCount: 3, finishedAt: null, items: [] } as unknown as TrainingSession);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(BattleNavbar);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    (el.querySelector('.header__back') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(navigate).not.toHaveBeenCalled();
    expect(el.querySelector('#leave-title')!.textContent).toContain('Sair do treino?');
    expect(el.textContent).toContain('O ouro pago não volta.');

    const leave = Array.from(el.querySelectorAll<HTMLButtonElement>('.leave__actions button')).find(b => b.textContent!.includes('Sair do treino'))!;
    leave.click();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(r => r.url.endsWith('/academy/sessions/s9/abandon') && r.method === 'POST').flush(null);
    expect(navigate).toHaveBeenCalledWith('/mundo?predio=academia', { replaceUrl: true });
  });

  it('Voltar from a finished training (or a quest) just goes back, without asking', () => {
    const state = TestBed.inject(BattleStateService);
    state.quest.set(quest({}));
    state.training.set({ id: 's9', questionCount: 1, finishedAt: '2026-12-22T10:00:00Z', items: [] } as unknown as TrainingSession);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(BattleNavbar);
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('.header__back') as HTMLButtonElement).click();
    expect(navigate).toHaveBeenCalledWith('/mundo?predio=academia', { replaceUrl: true });
  });
});
