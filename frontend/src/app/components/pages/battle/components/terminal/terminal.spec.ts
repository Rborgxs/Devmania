import { TestBed } from '@angular/core/testing';
import { Terminal } from './terminal';
import { BattleStateService } from '../../../../../services/battle-state';

describe('Terminal', () => {
  it('shows the last run like the duel terminal, with logs and the failing input', () => {
    const fixture = TestBed.createComponent(Terminal);
    const state = TestBed.inject(BattleStateService);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Rodar e Debug testam os exemplos públicos');

    state.consoleOutput.set({
      action: 'Debug',
      pending: false,
      error: null,
      response: {
        compileError: false,
        message: null,
        passedTests: 1,
        totalTests: 2,
        tests: [
          { order: 1, hidden: false, passed: true, error: 'None', message: null, timeMs: 3, inputJson: '[2]', expectedJson: '4', actualJson: '4', logs: ['x = 2'] },
          { order: 2, hidden: false, passed: false, error: 'WrongAnswer', message: 'resposta errada', timeMs: 2, inputJson: '[3]', expectedJson: '6', actualJson: '5', logs: [] }
        ]
      }
    });
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Debug: 1 de 2 testes públicos passaram.');
    expect(text).toContain('✔ Teste 1');
    expect(text).toContain('› x = 2');
    expect(text).toContain('✘ Teste 2: resposta errada');
    expect(text).toContain('entrada [3] · esperado 6 · recebido 5');
  });

  it('keeps the CMD in its own tab', () => {
    const fixture = TestBed.createComponent(Terminal);
    fixture.componentInstance.tab.set('cmd');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.terminal__input')).not.toBeNull();
  });
});
