import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { Academia } from './academia';
import { WalletService } from '../../../../services/wallet';
import { AcademyOverview } from '../../../../core/api/academy.models';

const overview: AcademyOverview = {
  topics: [
    { topic: 'Arrays', label: 'arrays', easy: 5, medium: 2, hard: 0 },
    { topic: 'Strings', label: 'textos', easy: 3, medium: 3, hard: 3 }
  ],
  prices: [
    { difficulty: 'Easy', pricePerQuestion: 12 },
    { difficulty: 'Medium', pricePerQuestion: 20 },
    { difficulty: 'Hard', pricePerQuestion: 35 }
  ],
  allowedCounts: [1, 3, 5],
  freeCredits: [{ id: 'c1', difficulty: 'Hard', createdAt: '2026-12-21T12:00:00Z' }],
  sessions: []
};

describe('Academia', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Academia],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });
    http = TestBed.inject(HttpTestingController);
  });

  function open() {
    const fixture = TestBed.createComponent(Academia);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/academy/topics')).flush(overview);
    http.expectOne(r => r.url.endsWith('/stats/me')).flush('falhou', { status: 500, statusText: 'Erro' });
    fixture.detectChanges();
    return fixture;
  }

  it('prices the session by difficulty and count', () => {
    const academy = open().componentInstance;
    academy.difficulty.set('Medium');
    academy.count.set(3);
    expect(academy.price()).toBe(60);
  });

  it('only buys with enough gold and enough problems', () => {
    const academy = open().componentInstance;
    const wallet = TestBed.inject(WalletService);

    wallet.setBalance(10);
    expect(academy.canBuy()).toBe(false);

    wallet.setBalance(500);
    academy.difficulty.set('Medium');
    academy.count.set(3);
    expect(academy.available()).toBe(2);
    expect(academy.canBuy()).toBe(false);

    academy.count.set(1);
    expect(academy.canBuy()).toBe(true);
  });

  it('buys a training, debits the wallet and opens the session', () => {
    const academy = open().componentInstance;
    const wallet = TestBed.inject(WalletService);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    wallet.setBalance(100);

    academy.buy();
    const request = http.expectOne(r => r.url.endsWith('/academy/sessions'));
    expect(request.request.body).toEqual({ topic: 'Arrays', difficulty: 'Easy', count: 1 });
    request.flush({ id: 's1' });

    expect(wallet.coins()).toBe(88);
    expect(navigate).toHaveBeenCalledWith(['/treino', 's1']);
  });

  it('uses the mentor credit without spending gold', () => {
    const fixture = open();
    const wallet = TestBed.inject(WalletService);
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    wallet.setBalance(100);

    fixture.componentInstance.creditTopic.set('Strings');
    fixture.componentInstance.useCredit(overview.freeCredits[0]);
    const request = http.expectOne(r => r.url.endsWith('/academy/sessions'));
    expect(request.request.body).toEqual({ topic: 'Strings', freeCreditId: 'c1' });
    request.flush({ id: 's2' });

    expect(wallet.coins()).toBe(100);
  });

  it('shows the server error when the purchase fails', () => {
    const fixture = open();
    TestBed.inject(WalletService).setBalance(100);

    fixture.componentInstance.buy();
    http.expectOne(r => r.url.endsWith('/academy/sessions'))
      .flush({ detail: 'Saldo de ouro insuficiente.' }, { status: 422, statusText: 'Unprocessable' });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Saldo de ouro insuficiente.');
    expect(fixture.componentInstance.busy()).toBe(false);
  });
});
