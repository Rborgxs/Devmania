import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Terminal } from './terminal';
import { BattleStateService } from '../../../../../services/battle-state';

describe('Terminal (Output)', () => {
  it('shows each test with ✔/✘, the logs and the 1/2 summary', () => {
    const fixture = TestBed.createComponent(Terminal);
    const state = TestBed.inject(BattleStateService);
    state.consoleOutput.set({
      action: 'Rodar',
      pending: false,
      error: null,
      at: '12:04:51',
      response: {
        compileError: false,
        message: null,
        passedTests: 1,
        totalTests: 2,
        tests: [
          { order: 1, hidden: false, passed: true, error: 'None', message: null, timeMs: 3, inputJson: '[[1,2,3,4,6]]', expectedJson: '12', actualJson: '12', logs: ['x = 2'] },
          { order: 2, hidden: false, passed: false, error: 'WrongAnswer', message: 'resposta errada', timeMs: 2, inputJson: '[[-2,-3]]', expectedJson: '-2', actualJson: '0', logs: [] }
        ]
      }
    });
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('[12:04:51] Executando testes públicos');
    expect(text).toContain('✔ Teste 1 · [1,2,3,4,6] → 12');
    expect(text).toContain('› x = 2');
    expect(text).toContain('✘ Teste 2 · [-2,-3] → esperado -2, recebido 0');
    expect(text).toContain('1/2 testes passaram');
  });

  it('runs whitelisted commands and shows refusals in red; the trash clears everything', () => {
    const fixture = TestBed.createComponent(Terminal);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    fixture.componentInstance.draft.set('rm -rf /');
    fixture.componentInstance.runCommand();
    http.expectOne('/api/v1/terminal/commands').flush({ command: 'rm -rf /', accepted: false, output: 'comando não permitido nesta prática' });
    fixture.detectChanges();

    const refusal = fixture.nativeElement.querySelector('.output__line--fail') as HTMLElement;
    expect(refusal.textContent).toContain('comando não permitido nesta prática');

    (fixture.nativeElement.querySelector('.output__clear') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).not.toContain('rm -rf');
    http.verify();
  });
});
