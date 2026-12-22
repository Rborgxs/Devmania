import { ShopItemDto } from '../../../../core/api/shop.models';
import { filterPets, missingLabel, skinFamilies } from './shopping.logic';

function item(id: number, assetUrl: string, extra: Partial<ShopItemDto> = {}): ShopItemDto {
  return {
    id, name: assetUrl, description: '', type: 'Skin', slot: 'Skin', rarity: 'Rare', currency: 'Gold', price: 120,
    assetUrl, layerOrder: 0, owned: false, equipped: false, ...extra
  };
}

describe('shopping.logic', () => {
  it('groups skins by family and level, joining the starter (level 1) from the inventory', () => {
    const shop = [item(2, 'cavaleiro-2'), item(3, 'cavaleiro-3', { currency: 'Jewel', price: 12, rarity: 'Epic' }), item(6, 'orc-2')];
    const owned = [item(1, 'cavaleiro-1', { owned: true, equipped: true, rarity: 'Common', price: 0 }), item(4, 'orc-1', { owned: true, rarity: 'Common' })];

    const families = skinFamilies(shop, owned);

    expect(families.map(f => f.name)).toEqual(['Cavaleiro', 'Orc']);
    expect(families[0].levels.map(l => l?.assetUrl)).toEqual(['cavaleiro-1', 'cavaleiro-2', 'cavaleiro-3']);
    expect(families[0].levels[0]!.equipped).toBe(true);
    expect(families[1].levels.map(l => l?.assetUrl ?? null)).toEqual(['orc-1', 'orc-2', null]);
  });

  it('keeps the owned flag from the inventory when the shop also lists the item', () => {
    const families = skinFamilies([item(2, 'monstro-2')], [item(2, 'monstro-2', { owned: true })]);
    expect(families[0].name).toBe('Vampiro');
    expect(families[0].levels[1]!.owned).toBe(true);
  });

  it('filters animals by rarity and by "not mine"', () => {
    const pets = [
      item(10, 'gato', { slot: 'Pet', rarity: 'Rare', owned: true }),
      item(11, 'galo', { slot: 'Pet', rarity: 'Common' }),
      item(12, 'cavaleiro-2')
    ];
    expect(filterPets(pets, 'all').map(p => p.id)).toEqual([10, 11]);
    expect(filterPets(pets, 'Common').map(p => p.id)).toEqual([11]);
    expect(filterPets(pets, 'mine-not').map(p => p.id)).toEqual([11]);
  });

  it('says how much is missing, in gold or jewels', () => {
    expect(missingLabel({ price: 120, currency: 'Gold' }, 100)).toBe('Faltam 20 de ouro');
    expect(missingLabel({ price: 12, currency: 'Jewel' }, 8)).toBe('Faltam 4 joias');
    expect(missingLabel({ price: 12, currency: 'Jewel' }, 11)).toBe('Faltam 1 joia');
  });
});
