import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Shopping } from './shopping';
import { WalletService } from '../../../../services/wallet';
import { ShopItemDto } from '../../../../core/api/shop.models';

function item(id: number, assetUrl: string, extra: Partial<ShopItemDto> = {}): ShopItemDto {
  return {
    id, name: assetUrl, description: 'Descrição', type: 'Skin', slot: 'Skin', rarity: 'Rare', currency: 'Gold', price: 120,
    assetUrl, layerOrder: 0, owned: false, equipped: false, ...extra
  };
}

const SHOP = [
  item(2, 'cavaleiro-2', { name: 'Cavaleiro de Prata' }),
  item(3, 'cavaleiro-3', { name: 'Cavaleiro Real', rarity: 'Epic', currency: 'Jewel', price: 12 }),
  item(20, 'ovelha', { name: 'Ovelha', type: 'Pet', slot: 'Pet', price: 90 }),
  item(21, 'gato', { name: 'Gato', type: 'Pet', slot: 'Pet', owned: true, price: 100 })
];
const INVENTORY = { items: [{ item: item(1, 'cavaleiro-1', { name: 'Cavaleiro', owned: true, equipped: true, rarity: 'Common', price: 0 }), acquiredAt: '' }], equipped: [{ slot: 'Skin', itemId: 1 }] };

describe('Shopping', () => {
  let http: HttpTestingController;

  function open(gold: number, jewels: number, tab: 'skins' | 'pets' = 'skins') {
    TestBed.configureTestingModule({ imports: [Shopping] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(WalletService).setBalance(gold, jewels);
    const fixture = TestBed.createComponent(Shopping);
    fixture.componentRef.setInput('initialTab', tab);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/shop/items')).flush(SHOP);
    http.expectOne(r => r.url.endsWith('/inventory')).flush(INVENTORY);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('shows the skin family with the starter level from the inventory and selects the first one to buy', () => {
    const { el } = open(1250, 8);
    const family = el.querySelector('.family')!;
    expect(family.textContent).toContain('Cavaleiro');
    expect(family.querySelector('.item__badge')!.textContent).toContain('Equipada');
    expect(el.querySelector('.showcase__name')!.textContent).toContain('Cavaleiro de Prata');
    expect(el.querySelector('.buy')!.textContent).toContain('Comprar por');
  });

  it('disables buying without balance and says how much is missing', () => {
    const { fixture, el } = open(1250, 8);
    Array.from(el.querySelectorAll<HTMLButtonElement>('.item')).find(b => b.textContent!.includes('Cavaleiro Real'))!.click();
    fixture.detectChanges();
    const buy = el.querySelector('.buy') as HTMLButtonElement;
    expect(buy.disabled).toBe(true);
    expect(buy.textContent).toContain('Faltam 4 joias');
  });

  it('buys and updates the wallet without reloading the page', () => {
    const { fixture, el } = open(1250, 8);
    (el.querySelector('.buy') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/shop/items/2/purchase')).flush({ item: { ...SHOP[0], owned: true }, wallet: { gold: 1130, jewels: 8 } });
    http.expectOne(r => r.url.endsWith('/inventory')).flush(INVENTORY);
    fixture.detectChanges();
    expect(TestBed.inject(WalletService).coins()).toBe(1130);
    expect(el.querySelector('.building__balance')!.textContent).toContain('1.130');
  });

  it('opens on the Animals tab with rarity borders, "Já é seu" and the vet note', () => {
    const { el } = open(1250, 8, 'pets');
    expect(el.querySelector('[role="tab"][aria-selected="true"]')!.textContent).toContain('Animais');
    const animals = Array.from(el.querySelectorAll('.animal'));
    expect(animals.length).toBe(2);
    expect(animals[1].classList.contains('animal--owned')).toBe(true);
    expect(animals[1].textContent).toContain('Já é seu');
    expect(el.querySelector('.showcase__note')!.textContent).toContain('Veterinário');
    expect(el.querySelector('.catalog__count')!.textContent).toContain('1 de 2 são seus');
  });
});
