// Tipos da loja e do inventário (backend/src/DevMania.Application/Dtos/ShopDtos.cs).

export type ItemType = 'Skin' | 'Pet';
export type ItemSlot = 'Weapon' | 'Head' | 'Torso' | 'Back' | 'Feet' | 'Pet';
export type ItemRarity = 'Common' | 'Uncommon' | 'Rare' | 'Epic' | 'Legendary' | 'Mythic';
export type Currency = 'Gold' | 'Jewel';

/** Item com um preço só: Comum a Rara em ouro, Épica a Mítica em joias. */
export interface ShopItemDto {
  id: number;
  name: string;
  description: string;
  type: ItemType;
  slot: ItemSlot;
  rarity: ItemRarity;
  currency: Currency;
  price: number;
  /** Nula até a arte do avatar em camadas (fase 5): a tela mostra o ícone do slot. */
  assetUrl: string | null;
  layerOrder: number;
  owned: boolean;
  equipped: boolean;
}

export interface WalletDto {
  gold: number;
  jewels: number;
}

export interface PurchaseResultDto {
  item: ShopItemDto;
  wallet: WalletDto;
}

export interface InventoryItemDto {
  item: ShopItemDto;
  acquiredAt: string;
}

export interface EquippedSlotDto {
  slot: ItemSlot;
  itemId: number;
}

export interface InventoryDto {
  items: InventoryItemDto[];
  equipped: EquippedSlotDto[];
}
