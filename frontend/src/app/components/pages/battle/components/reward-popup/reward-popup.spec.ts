import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { RewardPopup } from './reward-popup';
import { BattleStateService } from '../../../../../services/battle-state';
import { QuestDetail, SubmitResponse } from '../../../../../core/api/api.models';

const quest = { id: 7, kind: 'Daily', files: [], starters: [] } as unknown as QuestDetail;

function victory(state: BattleStateService, first: boolean): void {
  state.quest.set(quest);
  const submit: SubmitResponse = {
    passed: true, compileError: false, message: null, passedTests: 3, totalTests: 3, tests: [],
    reward: first ? { gold: 50, goldBalance: 100, durationSeconds: 272, hintsUsed: 0, goldSpentOnHints: 0, freeTrainingGranted: false } : null,
    alreadyCompleted: !first, finalDurationSeconds: 272, firstCompletion: first
  };
  state.lastSubmit.set(submit);
  state.setSubmitPhase('victory');
}

describe('RewardPopup', () => {
  function setup(first = true) {
    const state = TestBed.inject(BattleStateService);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    victory(state, first);
    const fixture = TestBed.createComponent(RewardPopup);
    fixture.detectChanges();
    return { fixture, state, navigate };
  }

  it('shows the gold and the final time', () => {
    const { fixture } = setup();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('QUEST CONCLUÍDA');
    expect(text).toContain('+50 ouro');
    expect(text).toContain('Tempo: 04:32');
  });

  it('second time: only the time, no gold', () => {
    const { fixture } = setup(false);
    expect(fixture.nativeElement.querySelector('.reward__gold')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Tempo: 04:32');
  });

  it.each([
    ['×', (f: HTMLElement) => (f.querySelector('.reward__close') as HTMLButtonElement).click()],
    ['Continuar', (f: HTMLElement) => (f.querySelector('.reward__continue') as HTMLButtonElement).click()],
    ['Esc', () => document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))]
  ])('%s closes and goes to the solutions', (_, act) => {
    const { fixture, state, navigate } = setup();
    act(fixture.nativeElement);
    fixture.detectChanges();
    expect(state.submitPhase()).toBe('idle');
    expect(navigate).toHaveBeenCalledWith(['/quests', 7, 'solucoes']);
    expect(fixture.nativeElement.querySelector('.reward')).toBeNull();
  });
});
