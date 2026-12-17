import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';

import { Placement } from './placement';

describe('Placement', () => {
  let fixture: ComponentFixture<Placement>;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Placement],
    }).compileComponents();

    fixture = TestBed.createComponent(Placement);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  it('mostra o botão de começar quando a colocação não foi feita', async () => {
    http.expectOne('/api/v1/placement').flush({ done: false, league: null, division: null, activeMatchId: null });
    await fixture.whenStable();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Começar os 3 desafios');
    expect(text).toContain('Pedra 3');
  });

  it('mostra a divisão quando a colocação já foi feita', async () => {
    http.expectOne('/api/v1/placement').flush({ done: true, league: 'Madeira', division: 2, activeMatchId: null });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Madeira 2');
  });
});
