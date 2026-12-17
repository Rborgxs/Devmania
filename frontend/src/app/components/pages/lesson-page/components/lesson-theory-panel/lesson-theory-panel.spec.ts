import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LessonTheoryPanel } from './lesson-theory-panel';
import { LessonService } from '../../../../../services/lesson';

describe('LessonTheoryPanel', () => {
  let component: LessonTheoryPanel;
  let fixture: ComponentFixture<LessonTheoryPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LessonTheoryPanel],
    }).compileComponents();

    fixture = TestBed.createComponent(LessonTheoryPanel);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('lesson', Object.values(TestBed.inject(LessonService).lessons())[0]);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
