import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ShopItemCard } from './shop-item-card';
import { ShopService } from '../../../../../../../services/shop';

describe('ShopItemCard', () => {
  let component: ShopItemCard;
  let fixture: ComponentFixture<ShopItemCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ShopItemCard],
    }).compileComponents();

    fixture = TestBed.createComponent(ShopItemCard);
    // Inputs obrigatórios, com os dados de exemplo da tela.
    fixture.componentRef.setInput('item', TestBed.inject(ShopService).items()[0]);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders the given data', () => {
    expect(fixture.nativeElement.textContent).toContain(TestBed.inject(ShopService).items()[0].name);
  });
});
