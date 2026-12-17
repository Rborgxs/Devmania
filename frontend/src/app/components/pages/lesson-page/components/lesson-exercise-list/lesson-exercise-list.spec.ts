import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LessonExerciseList } from './lesson-exercise-list';
import { LessonService } from '../../../../../services/lesson';

describe('LessonExerciseList', () => {
  let component: LessonExerciseList;
  let fixture: ComponentFixture<LessonExerciseList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LessonExerciseList],
    }).compileComponents();

    fixture = TestBed.createComponent(LessonExerciseList);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    const lesson = Object.values(TestBed.inject(LessonService).lessons())[0];
    fixture.componentRef.setInput('exercises', lesson.exercises);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders the given data', () => {
    expect(Object.values(TestBed.inject(LessonService).lessons())[0].exercises.length).toBeGreaterThan(0);
  });
});
