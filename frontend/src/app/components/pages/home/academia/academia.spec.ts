import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { Academia } from './academia';
import { WalletService } from '../../../../services/wallet';
import { AcademyOverview, PlayerStats } from '../../../../core/api/academy.models';

const overview: AcademyOverview = {
  topics: [
    { topic: 'Arrays', label: 'Arrays', easy: 20, medium: 8, hard: 4 },
    { topic: 'Recursion', label: 'Recursão', easy: 8, medium: 8, hard: 8 },
    { topic: 'Math', label: 'Matemática', easy: 10, medium: 8, hard: 4 }
  ],
  prices: [
    { difficulty: 'Easy', pricePerQuestion: 12 },
    { difficulty: 'Medium', pricePerQuestion: 20 },
    { difficulty: 'Hard', pricePerQuestion: 35 }
  ],
  allowedCounts: [1, 3, 5],
  freeCredits: [{ id: 'c1', difficulty: 'Medium', createdAt: '2026-12-21T12:00:00Z' }],
  sessions: [{ id: 's1', topic: 'Arrays', difficulty: 'Medium', questionCount: 3, solved: 3, fromMentor: false, startedAt: new Date().toISOString(), finishedAt: null }]
};

const stats: PlayerStats = {
  topics: [
    { topic: 'Arrays', label: 'Arrays', attempts: 12, successes: 11, successRate: 0.92, avgDurationMs: 240_000, lastPracticedAt: null, topError: 'None' },
    { topic: 'Recursion', label: 'Recursão', attempts: 10, successes: 5, successRate: 0.48, avgDurationMs: 260_000, lastPracticedAt: null, topError: 'None' }
  ],
  daily: [{ date: '2026-12-20', attempts: 4, successes: 3 }]
};

describe('Academia', () => {
  let http: HttpTestingController;

  function open(gold = 1250, data: AcademyOverview = overview) {
    TestBed.configureTestingModule({ imports: [Academia] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(WalletService).setBalance(gold, 0);
    const fixture = TestBed.createComponent(Academia);
    fixture.componentRef.setInput('mode', 'map');
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/academy/topics')).flush(data);
    http.expectOne(r => r.url.endsWith('/stats/me')).flush(stats);
    http.expectOne(r => r.url.endsWith('/mentor/today')).flush({ date: '2026-12-22', masterName: 'Aldric', masterImageUrl: null, advice: [], freeTrainings: 1, topics: [] });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const names = () => Array.from(el.querySelectorAll('.card__name')).map(n => n.textContent!.trim());
    return { fixture, el, names };
  }

  it('lists the topics by complexity, marks the weakest with the master tip and shows the performance', () => {
    const { el, names } = open();
    expect(names()).toEqual(['Arrays', 'Matemática', 'Recursão']);
    const hint = el.querySelector('.card--hint')!;
    expect(hint.querySelector('.card__name')!.textContent).toContain('Recursão');
    expect(hint.querySelector('.card__seal')!.textContent).toContain('Dica do mestre');
    expect(el.querySelector('.card__never')!.textContent).toContain('nunca treinado');
    expect(Array.from(el.querySelectorAll('.num strong')).map(n => n.textContent!.trim())).toEqual(['75%', '1', '4m09s']);
    expect(el.querySelector('.recent__score')!.textContent).toContain('3/3');
  });

  it('filters with the search box and sorts by complexity down', () => {
    const { fixture, el, names } = open();
    const input = el.querySelector('.search__input') as HTMLInputElement;
    input.value = 'recur';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(names()).toEqual(['Recursão']);

    input.value = '';
    input.dispatchEvent(new Event('input'));
    (el.querySelector('.sort__btn') as HTMLButtonElement).click();
    fixture.detectChanges();
    Array.from(el.querySelectorAll<HTMLButtonElement>('.sort__item')).find(b => b.textContent!.includes('Complexidade ↓'))!.click();
    fixture.detectChanges();
    expect(names()[0]).toBe('Recursão');
  });

  it('the free credit locks 1 question in its difficulty, shows "Grátis" and sends freeCreditId', () => {
    const { fixture, el } = open();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    (el.querySelector('.card--hint') as HTMLButtonElement).click();
    fixture.detectChanges();

    const sw = el.querySelector('[role="switch"]') as HTMLButtonElement;
    expect(sw.getAttribute('aria-checked')).toBe('true');
    const counts = Array.from(el.querySelectorAll<HTMLButtonElement>('.count'));
    expect(counts.find(c => c.getAttribute('aria-checked') === 'true')!.textContent!.trim()).toBe('1');
    expect(counts.find(c => c.textContent!.trim() === '3')!.disabled).toBe(true);
    expect(el.querySelector('.total__value')!.textContent).toContain('Grátis');
    expect(el.querySelector('.total__old')!.textContent!.trim()).toBe('20');

    (el.querySelector('.total__go') as HTMLButtonElement).click();
    const req = http.expectOne(r => r.url.endsWith('/academy/sessions'));
    expect(req.request.body).toEqual({ topic: 'Recursion', freeCreditId: 'c1' });
    req.flush({ id: 'sess-9' });
    expect(navigate).toHaveBeenCalledWith(['/treino', 'sess-9']);
  });

  it('turning the credit off, computes price × quantity and blocks when gold is missing', () => {
    const { fixture, el } = open(50);
    (el.querySelector('.card') as HTMLButtonElement).click();
    fixture.detectChanges();
    (el.querySelector('[role="switch"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    Array.from(el.querySelectorAll<HTMLButtonElement>('.count')).find(c => c.textContent!.trim() === '3')!.click();
    fixture.detectChanges();

    expect(el.querySelector('.total__value')!.textContent).toContain('60');
    // O botão mostra o preço real (não "Faltam"), desabilitado, com o saldo em vermelho ao lado.
    const go = el.querySelector('.total__go') as HTMLButtonElement;
    expect(go.disabled).toBe(true);
    expect(go.textContent).toContain('60 de ouro');
    expect(go.title).toBe('Falta ouro: você tem 50 de 60.');
    expect(el.querySelector('.total__missing .price-shortfall__balance')!.textContent).toBe('50 de ouro');
    expect(el.textContent).not.toContain('Faltam');
  });

  it('as a page (/academia), Voltar goes to the map instead of history back (which could reopen a training)', () => {
    const { fixture } = open();
    fixture.componentRef.setInput('mode', 'route');
    fixture.detectChanges();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture.componentInstance.back();
    expect(navigate).toHaveBeenCalledWith('/mundo');
  });
});
