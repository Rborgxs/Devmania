import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SubjectCard } from './subject-card';
import { AcademiaService } from '../../../../../../services/academia';

describe('SubjectCard', () => {
  let component: SubjectCard;
  let fixture: ComponentFixture<SubjectCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SubjectCard],
    }).compileComponents();

    fixture = TestBed.createComponent(SubjectCard);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('subject', TestBed.inject(AcademiaService).subjects()[0]);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders the given data', () => {
    expect(fixture.nativeElement.textContent).toContain(TestBed.inject(AcademiaService).subjects()[0].name);
  });
});
