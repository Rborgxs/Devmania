import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ChestSlot } from './chest-slot';
import { ChestService } from '../../../../../../../services/chest';

describe('ChestSlot', () => {
  let component: ChestSlot;
  let fixture: ComponentFixture<ChestSlot>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChestSlot],
    }).compileComponents();

    fixture = TestBed.createComponent(ChestSlot);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('chest', TestBed.inject(ChestService).chests()[0]);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
