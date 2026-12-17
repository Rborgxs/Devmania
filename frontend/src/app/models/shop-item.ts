import { ItemRarity, ItemSlot, ShopItemDto } from '../core/api/shop.models';

/** Item da loja como a API devolve (com "possuo" e "equipado"). */
export type ShopItem = ShopItemDto;

export type OwnershipFilter = 'todos' | 'possuidos' | 'nao-possuidos';

/** Rótulo e ícone de cada slot. Os itens ainda não têm arte: a tela mostra o ícone (fase 5). */
export const SLOT_INFO: Record<ItemSlot, { label: string; icon: string }> = {
  Weapon: { label: 'Armas', icon: '⚔️' },
  Head: { label: 'Cabeça', icon: '🪖' },
  Torso: { label: 'Corpo', icon: '🛡️' },
  Back: { label: 'Costas', icon: '🧣' },
  Feet: { label: 'Pés', icon: '🥾' },
  Pet: { label: 'Pets', icon: '🐉' }
};

export const SLOTS: ItemSlot[] = ['Weapon', 'Head', 'Torso', 'Back', 'Feet', 'Pet'];

/** Rótulo e a classe de cor (data-rarity) de cada raridade. */
export const RARITY_INFO: Record<ItemRarity, { label: string; slug: string }> = {
  Common: { label: 'Comum', slug: 'comum' },
  Uncommon: { label: 'Incomum', slug: 'incomum' },
  Rare: { label: 'Rara', slug: 'rara' },
  Epic: { label: 'Épica', slug: 'epica' },
  Legendary: { label: 'Lendária', slug: 'lendaria' },
  Mythic: { label: 'Mítica', slug: 'mitica' }
};

export const RARITIES: ItemRarity[] = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary', 'Mythic'];

/** "450 de ouro" ou "45 joias". */
export function priceLabel(item: Pick<ShopItemDto, 'price' | 'currency'>): string {
  return item.currency === 'Gold' ? `${item.price} de ouro` : `${item.price} ${item.price === 1 ? 'joia' : 'joias'}`;
}
