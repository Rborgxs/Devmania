import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SolutionModal } from './solution-modal';
import { CommunitySolutionsService } from '../../../../../services/community-solutions';

describe('SolutionModal', () => {
  let component: SolutionModal;
  let fixture: ComponentFixture<SolutionModal>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SolutionModal],
    }).compileComponents();

    fixture = TestBed.createComponent(SolutionModal);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    const post = TestBed.inject(CommunitySolutionsService).posts()[0];
    fixture.componentRef.setInput('post', post);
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
