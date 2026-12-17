import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DuelHeader } from './duel-header';
import { DuelSession } from '../../../../../../services/duel-session';

describe('DuelHeader', () => {
  let component: DuelHeader;
  let fixture: ComponentFixture<DuelHeader>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DuelHeader],
      providers: [DuelSession],
    }).compileComponents();

    fixture = TestBed.createComponent(DuelHeader);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
