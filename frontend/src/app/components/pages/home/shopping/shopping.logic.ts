import { ItemRarity, ShopItemDto } from '../../../../core/api/shop.models';

// Famílias de skin pelo prefixo do id no manifest (o sufixo -1/-2/-3 é o nível).
export const FAMILIES: { prefix: string; name: string }[] = [
  { prefix: 'cavaleiro', name: 'Cavaleiro' },
  { prefix: 'monstro', name: 'Vampiro' },
  { prefix: 'orc', name: 'Orc' }
];

export interface SkinFamily {
  prefix: string;
  name: string;
  // Índices 0, 1, 2 = níveis 1, 2, 3; nulo quando o nível não existe (ainda).
  levels: (ShopItemDto | null)[];
}

export function skinLevel(assetUrl: string | null): { prefix: string; level: number } | null {
  const match = /^([a-z]+)-(\d)$/.exec(assetUrl ?? '');
  return match ? { prefix: match[1], level: Number(match[2]) } : null;
}

// A loja não lista as skins de brinde (nível 1): elas vêm do inventário. Junta as duas fontes.
export function skinFamilies(shopItems: ShopItemDto[], owned: ShopItemDto[]): SkinFamily[] {
  const byAsset = new Map<string, ShopItemDto>();
  for (const item of [...owned, ...shopItems]) {
    if (item.slot !== 'Skin' || !item.assetUrl) continue;
    const previous = byAsset.get(item.assetUrl);
    // O inventário diz se é seu e se está equipada; a loja traz o preço.
    byAsset.set(item.assetUrl, previous ? { ...item, owned: previous.owned || item.owned, equipped: previous.equipped || item.equipped } : item);
  }

  return FAMILIES.map(family => ({
    ...family,
    levels: [1, 2, 3].map(level => byAsset.get(`${family.prefix}-${level}`) ?? null)
  })).filter(f => f.levels.some(l => l !== null));
}

export type PetFilter = 'all' | 'Common' | 'Uncommon' | 'Rare' | 'mine-not';

export function filterPets(items: ShopItemDto[], filter: PetFilter): ShopItemDto[] {
  const pets = items.filter(i => i.slot === 'Pet');
  if (filter === 'all') return pets;
  if (filter === 'mine-not') return pets.filter(i => !i.owned);
  return pets.filter(i => i.rarity === filter);
}

export const RARITY_LABEL: Record<ItemRarity, string> = {
  Common: 'Comum',
  Uncommon: 'Incomum',
  Rare: 'Raro',
  Epic: 'Épico',
  Legendary: 'Lendário',
  Mythic: 'Mítico'
};

export function missingLabel(item: Pick<ShopItemDto, 'price' | 'currency'>, balance: number): string {
  const missing = Math.max(0, item.price - balance);
  return item.currency === 'Gold' ? `Faltam ${missing} de ouro` : `Faltam ${missing} ${missing === 1 ? 'joia' : 'joias'}`;
}
