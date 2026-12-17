import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SolutionPost } from './solution-post';
import { CommunitySolutionsService } from '../../../../../services/community-solutions';

describe('SolutionPost', () => {
  let component: SolutionPost;
  let fixture: ComponentFixture<SolutionPost>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SolutionPost],
    }).compileComponents();

    fixture = TestBed.createComponent(SolutionPost);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('post', TestBed.inject(CommunitySolutionsService).posts()[0]);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders the given data', () => {
    expect(fixture.nativeElement.textContent).toContain(TestBed.inject(CommunitySolutionsService).posts()[0].author);
  });
});
