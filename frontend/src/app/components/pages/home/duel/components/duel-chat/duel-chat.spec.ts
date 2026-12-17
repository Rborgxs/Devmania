import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DuelChat } from './duel-chat';
import { DuelSession } from '../../../../../../services/duel-session';

describe('DuelChat', () => {
  let component: DuelChat;
  let fixture: ComponentFixture<DuelChat>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DuelChat],
      providers: [DuelSession],
    }).compileComponents();

    fixture = TestBed.createComponent(DuelChat);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
