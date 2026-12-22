import { TestBed } from '@angular/core/testing';
import { PriceShortfall, formatPrice, shortfallTitle } from './price';

describe('price', () => {
  it('formats the real price, in gold or jewels', () => {
    expect(formatPrice(120)).toBe('120 de ouro');
    expect(formatPrice(1, 'Jewel')).toBe('1 joia');
    expect(formatPrice(3, 'Jewel')).toBe('3 joias');
  });

  it('explains the shortfall in the tooltip', () => {
    expect(shortfallTitle(120, 45)).toBe('Falta ouro: você tem 45 de 120.');
    expect(shortfallTitle(12, 8, 'Jewel')).toBe('Faltam joias: você tem 8 de 12.');
  });

  it('shows the balance in red with the explanation as title', () => {
    TestBed.configureTestingModule({ imports: [PriceShortfall] });
    const fixture = TestBed.createComponent(PriceShortfall);
    fixture.componentRef.setInput('price', 120);
    fixture.componentRef.setInput('balance', 45);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.price-shortfall__balance')!.textContent).toBe('45 de ouro');
    expect(el.getAttribute('title')).toBe('Falta ouro: você tem 45 de 120.');
  });
});
