import { ComponentFixture, TestBed } from '@angular/core/testing';

import { EloProgressBar } from './elo-progress-bar';

describe('EloProgressBar', () => {
  let component: EloProgressBar;
  let fixture: ComponentFixture<EloProgressBar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EloProgressBar],
    }).compileComponents();

    fixture = TestBed.createComponent(EloProgressBar);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('progressPercent', 40);
    fixture.componentRef.setInput('currentXp', 900);
    fixture.componentRef.setInput('xpIntoTier', 400);
    fixture.componentRef.setInput('xpNeededForNextTier', 1000);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
