import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { TavernRooms } from './tavern-rooms';

describe('TavernRooms', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [TavernRooms],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
  });

  function open(current = 'papo') {
    const fixture = TestBed.createComponent(TavernRooms);
    fixture.componentRef.setInput('current', current);
    fixture.componentRef.setInput('lines', []);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(r => r.url.endsWith('/tavern/rooms')).flush([
      { id: 'javascript', name: 'JavaScript', players: 3 },
      { id: 'papo', name: 'Papo livre', players: 1 }
    ]);
    fixture.detectChanges();
    return fixture;
  }

  it('lists the themes with how many players are in each, marking the current one', () => {
    const fixture = open();
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('.tavern__theme')) as HTMLButtonElement[];

    expect(buttons.map(b => b.textContent?.replace(/\s+/g, ' ').trim())).toEqual(['JavaScript 3', 'Papo livre 1']);
    expect(buttons[1].getAttribute('aria-checked')).toBe('true');
    expect(buttons[0].getAttribute('aria-checked')).toBe('false');
  });

  it('asks to change room when a theme is chosen', () => {
    const fixture = open();
    const chosen: string[] = [];
    fixture.componentInstance.choose.subscribe(id => chosen.push(id));

    (fixture.nativeElement.querySelector('.tavern__theme') as HTMLButtonElement).click();

    expect(chosen).toEqual(['javascript']);
  });

  it('shows no theme when the list fails', () => {
    const fixture = TestBed.createComponent(TavernRooms);
    fixture.componentRef.setInput('current', 'papo');
    fixture.componentRef.setInput('lines', []);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(r => r.url.endsWith('/tavern/rooms'))
      .flush('falhou', { status: 500, statusText: 'Erro' });

    expect(fixture.componentInstance.themes()).toEqual([]);
  });
});
