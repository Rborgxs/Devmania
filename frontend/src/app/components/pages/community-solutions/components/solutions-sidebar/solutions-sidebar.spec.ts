import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SolutionsSidebar } from './solutions-sidebar';

describe('SolutionsSidebar', () => {
  let component: SolutionsSidebar;
  let fixture: ComponentFixture<SolutionsSidebar>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SolutionsSidebar],
    }).compileComponents();

    fixture = TestBed.createComponent(SolutionsSidebar);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('activeFilter', 'curtidas');
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
