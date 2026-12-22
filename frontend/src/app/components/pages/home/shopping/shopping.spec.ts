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

  it('without balance, shows the real price disabled, the balance in red and why in the tooltip', () => {
    const { fixture, el } = open(1250, 8);
    Array.from(el.querySelectorAll<HTMLButtonElement>('.item')).find(b => b.textContent!.includes('Cavaleiro Real'))!.click();
    fixture.detectChanges();
    const buy = el.querySelector('.buy') as HTMLButtonElement;
    expect(buy.disabled).toBe(true);
    expect(buy.textContent).toContain('Comprar por');
    expect(buy.textContent).toContain('12');
    expect(buy.textContent).not.toContain('Faltam');
    expect(buy.title).toBe('Faltam joias: você tem 8 de 12.');
    expect(el.querySelector('.price-shortfall__balance')!.textContent).toBe('8 joias');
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

  it('opens on the Animals tab with rarity borders and "Já é seu", without the old notes', () => {
    const { el } = open(1250, 8, 'pets');
    expect(el.querySelector('[role="tab"][aria-selected="true"]')!.textContent).toContain('Animais');
    const animals = Array.from(el.querySelectorAll('.animal'));
    expect(animals.length).toBe(2);
    expect(animals[1].classList.contains('animal--owned')).toBe(true);
    expect(animals[1].textContent).toContain('Já é seu');
    expect(el.querySelector('.showcase__note')).toBeNull();
    expect(el.querySelector('.catalog__count')).toBeNull();
    expect(el.textContent).not.toContain('Chega com humor');
  });

  it('asks for the pet name before buying and sends it with the purchase', () => {
    const { fixture, el } = open(1250, 8, 'pets');
    (el.querySelector('.buy') as HTMLButtonElement).click();
    fixture.detectChanges();
    http.expectNone(r => r.url.endsWith('/purchase'));

    const dialog = el.querySelector('app-pet-name-dialog')!;
    expect(dialog.textContent).toContain('Dê um nome ao seu Ovelha');
    const input = dialog.querySelector('.pet-name__input') as HTMLInputElement;
    const confirm = dialog.querySelector('.pet-name__confirm') as HTMLButtonElement;
    expect(input.value.length).toBeGreaterThan(0);

    input.value = '   ';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(confirm.disabled).toBe(true);

    input.value = 'x'.repeat(21);
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(confirm.disabled).toBe(true);

    input.value = ' Lã ';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(confirm.disabled).toBe(false);
    confirm.click();
    fixture.detectChanges();

    const req = http.expectOne(r => r.url.endsWith('/shop/items/20/purchase'));
    expect(req.request.body).toEqual({ nickname: 'Lã' });
    req.flush({ item: { ...SHOP[2], owned: true }, wallet: { gold: 1160, jewels: 8 } });
    http.expectOne(r => r.url.endsWith('/inventory')).flush(INVENTORY);
    fixture.detectChanges();
    expect(el.querySelector('app-pet-name-dialog')).toBeNull();
    expect(el.querySelector('.showcase__msg')!.textContent).toContain('Lã agora é seu');
  });
});
