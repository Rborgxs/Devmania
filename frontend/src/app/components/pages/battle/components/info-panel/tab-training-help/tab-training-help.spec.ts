import { TestBed } from '@angular/core/testing';
import { TabTrainingHelp, HELP_STORAGE_PREFIX } from './tab-training-help';
import { BattleStateService } from '../../../../../../services/battle-state';
import { TrainingSession } from '../../../../../../core/api/academy.models';

const session = {
  id: 's1', topic: 'Arrays', topicLabel: 'Arrays', difficulty: 'Easy', questionCount: 2, fromMentor: false, startedAt: '', finishedAt: null,
  items: [
    { order: 1, problemId: 1001, title: 'O Maior Tesouro', hints: ['Use Math.max.', 'Um laço for...of.', 'let maior = nums[0];'] },
    { order: 2, problemId: 1002, title: 'Moedas Pares', hints: ['Use %.', 'Um acumulador.', 'let soma = 0;'] }
  ]
} as unknown as TrainingSession;

describe('TabTrainingHelp', () => {
  function render() {
    sessionStorage.clear();
    const state = TestBed.inject(BattleStateService);
    state.training.set(session);
    state.trainingOrder.set(1);
    const fixture = TestBed.createComponent(TabTrainingHelp);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const ask = () => el.querySelector('.help__ask') as HTMLButtonElement;
    return { fixture, el, state, ask };
  }

  it('asks the 3 orientations one by one: function, structure and skeleton (code)', () => {
    const { fixture, el, ask } = render();
    expect(el.querySelectorAll('.bubble').length).toBe(0);
    expect(ask().textContent).toContain('(1/3): Função');

    ask().click();
    fixture.detectChanges();
    expect(el.querySelector('.bubble__tag')!.textContent).toContain('1ª orientação · Função');
    expect(el.querySelector('.bubble__text')!.textContent).toBe('Use Math.max.');
    expect(ask().textContent).toContain('(2/3): Estrutura');

    ask().click();
    ask().click();
    fixture.detectChanges();
    expect(el.querySelectorAll('.bubble').length).toBe(3);
    expect(el.querySelector('.bubble__code')!.textContent).toContain('let maior = nums[0];');
    expect(ask().disabled).toBe(true);
    expect(ask().textContent).toContain('Você já viu as 3 orientações');
  });

  it('each question has its own orientations, and what was opened stays after a reload', () => {
    const { fixture, el, state, ask } = render();
    ask().click();
    fixture.detectChanges();
    expect(sessionStorage.getItem(`${HELP_STORAGE_PREFIX}s1:1`)).toBe('1');

    state.trainingOrder.set(2);
    fixture.detectChanges();
    expect(el.querySelectorAll('.bubble').length).toBe(0);

    state.trainingOrder.set(1);
    fixture.detectChanges();
    expect(el.querySelectorAll('.bubble').length).toBe(1);
  });
});
