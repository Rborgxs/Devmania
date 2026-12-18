import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ShopItemCard } from './shop-item-card';
import { ShopItemDto } from '../../../../../../../core/api/shop.models';

// O catálogo vem da API (o ShopService começa vazio): o card recebe um item fixo no formato do DTO.
const ITEM: ShopItemDto = {
  id: 4,
  name: 'Arco da Precisão',
  description: 'Acerta o alvo com exatidão de tipo.',
  type: 'Skin',
  slot: 'Weapon',
  rarity: 'Common',
  currency: 'Gold',
  price: 90,
  assetUrl: null,
  layerOrder: 50,
  owned: false,
  equipped: false
};

describe('ShopItemCard', () => {
  let component: ShopItemCard;
  let fixture: ComponentFixture<ShopItemCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ShopItemCard],
    }).compileComponents();

    fixture = TestBed.createComponent(ShopItemCard);
    fixture.componentRef.setInput('item', ITEM);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders the given data', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain(ITEM.name);
    expect(text).toContain('Comum');
    expect(text).toContain('90 de ouro');
  });
});
