import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PurchaseTrainingModal } from './purchase-training-modal';
import { AcademiaService } from '../../../../../../services/academia';

describe('PurchaseTrainingModal', () => {
  let component: PurchaseTrainingModal;
  let fixture: ComponentFixture<PurchaseTrainingModal>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PurchaseTrainingModal],
    }).compileComponents();

    fixture = TestBed.createComponent(PurchaseTrainingModal);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('subject', TestBed.inject(AcademiaService).subjects()[0]);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
