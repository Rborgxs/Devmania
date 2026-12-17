import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DuelDialogs } from './duel-dialogs';
import { DuelSession } from '../../../../../../services/duel-session';

describe('DuelDialogs', () => {
  let component: DuelDialogs;
  let fixture: ComponentFixture<DuelDialogs>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DuelDialogs],
      providers: [DuelSession],
    }).compileComponents();

    fixture = TestBed.createComponent(DuelDialogs);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
