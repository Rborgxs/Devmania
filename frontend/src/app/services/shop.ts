import { Injectable, computed, inject, signal } from '@angular/core';
import { ShopApi } from '../core/api/shop-api';
import { toApiError } from '../core/api/api-error';
import { InventoryDto, ItemRarity, ItemSlot, ShopItemDto } from '../core/api/shop.models';
import { WalletService } from './wallet';
import { AuthService } from './auth';
import { SoundService } from './sfx';

export type OwnershipFilter = 'todos' | 'possuidos' | 'nao-possuidos';

export const SLOT_INFO: Record<ItemSlot, { label: string; icon: string }> = {
  Weapon: { label: 'Armas', icon: '⚔️' },
  Head: { label: 'Cabeça', icon: '🪖' },
  Torso: { label: 'Corpo', icon: '🛡️' },
  Back: { label: 'Costas', icon: '🧣' },
  Feet: { label: 'Pés', icon: '🥾' },
  Pet: { label: 'Pets', icon: '🐾' },
  Skin: { label: 'Skins', icon: '🧙' }
};

// A loja vende skins e pets; os slots antigos (avatar em camadas) só aparecem no inventário de quem já tem.
export const SLOTS: ItemSlot[] = ['Skin', 'Pet'];
const LEGACY_SLOTS: ItemSlot[] = ['Weapon', 'Head', 'Torso', 'Back', 'Feet'];

export const RARITY_INFO: Record<ItemRarity, { label: string; slug: string }> = {
  Common: { label: 'Comum', slug: 'comum' },
  Uncommon: { label: 'Incomum', slug: 'incomum' },
  Rare: { label: 'Rara', slug: 'rara' },
  Epic: { label: 'Épica', slug: 'epica' },
  Legendary: { label: 'Lendária', slug: 'lendaria' },
  Mythic: { label: 'Mítica', slug: 'mitica' }
};

export const RARITIES: ItemRarity[] = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary', 'Mythic'];

export function priceLabel(item: Pick<ShopItemDto, 'price' | 'currency'>): string {
  return item.currency === 'Gold' ? `${item.price} de ouro` : `${item.price} ${item.price === 1 ? 'joia' : 'joias'}`;
}

@Injectable({ providedIn: 'root' })
export class ShopService {
  private readonly api = inject(ShopApi);
  private readonly wallet = inject(WalletService);
  private readonly sound = inject(SoundService);
  private readonly auth = inject(AuthService);

  readonly items = signal<ShopItemDto[]>([]);
  readonly inventory = signal<InventoryDto | null>(null);
  readonly loading = signal(false);
  readonly busyItemId = signal<number | null>(null);
  readonly message = signal<{ kind: 'success' | 'error'; text: string } | null>(null);

  readonly activeCategory = signal<ItemSlot>('Skin');
  readonly activeRarity = signal<ItemRarity | 'todas'>('todas');
  readonly ownershipFilter = signal<OwnershipFilter>('todos');

  readonly categories = SLOTS.map(id => ({ id, ...SLOT_INFO[id] }));
  readonly rarityOptions: { id: ItemRarity | 'todas'; label: string }[] = [
    { id: 'todas', label: 'Todas' },
    ...RARITIES.map(id => ({ id, label: RARITY_INFO[id].label }))
  ];

  readonly filteredItems = computed(() => {
    const slot = this.activeCategory();
    const rarity = this.activeRarity();
    const ownership = this.ownershipFilter();

    return this.items().filter(item =>
      item.slot === slot &&
      (rarity === 'todas' || item.rarity === rarity) &&
      (ownership === 'todos' || (ownership === 'possuidos') === item.owned));
  });

  readonly inventoryBySlot = computed(() => {
    const owned = this.inventory()?.items ?? [];
    const slots = [...SLOTS, ...LEGACY_SLOTS.filter(slot => owned.some(i => i.item.slot === slot))];
    return slots.map(slot => ({
      slot,
      ...SLOT_INFO[slot],
      equipped: owned.find(i => i.item.slot === slot && i.item.equipped)?.item ?? null,
      items: owned.filter(i => i.item.slot === slot).map(i => i.item)
    }));
  });

  load(): void {
    this.loading.set(true);
    this.api.items().subscribe({
      next: items => {
        this.items.set(items);
        this.loading.set(false);
      },
      error: error => {
        this.loading.set(false);
        this.message.set({ kind: 'error', text: toApiError(error).message });
      }
    });
  }

  loadInventory(): void {
    this.api.inventory().subscribe({
      next: inventory => this.inventory.set(inventory),
      error: error => this.message.set({ kind: 'error', text: toApiError(error).message })
    });
  }

  isOwned(itemId: number): boolean {
    return this.items().some(i => i.id === itemId && i.owned);
  }

  isEquipped(itemId: number): boolean {
    return this.items().some(i => i.id === itemId && i.equipped);
  }

  canAfford(item: ShopItemDto): boolean {
    return this.wallet.hasEnough(item.price, item.currency);
  }

  purchase(item: ShopItemDto, nickname?: string): void {
    if (item.owned || this.busyItemId() !== null) {
      return;
    }

    this.busyItemId.set(item.id);
    this.message.set(null);
    this.api.purchase(item.id, nickname).subscribe({
      next: result => {
        this.busyItemId.set(null);
        this.wallet.setBalance(result.wallet.gold, result.wallet.jewels);
        this.sound.play('buy');
        this.items.update(items => items.map(i => (i.id === item.id ? { ...i, owned: true } : i)));
        this.message.set({
          kind: 'success',
          text: nickname ? `${nickname} agora é seu. Cuide dele no Veterinário.` : `${item.name} agora é seu. Equipe no Inventário.`
        });
        if (this.inventory()) {
          this.loadInventory();
        }
      },
      error: error => {
        this.busyItemId.set(null);
        this.sound.play('error');
        this.message.set({ kind: 'error', text: toApiError(error).message });
      }
    });
  }

  equip(item: ShopItemDto): void {
    this.runEquipment(item.id, this.api.equip(item.slot, item.id));
  }

  unequip(slot: ItemSlot): void {
    this.runEquipment(null, this.api.unequip(slot));
  }

  private runEquipment(itemId: number | null, request: ReturnType<ShopApi['inventory']>): void {
    this.busyItemId.set(itemId ?? -1);
    this.message.set(null);
    request.subscribe({
      next: inventory => {
        this.busyItemId.set(null);
        this.applyInventory(inventory);
      },
      error: error => {
        this.busyItemId.set(null);
        this.message.set({ kind: 'error', text: toApiError(error).message });
      }
    });
  }

  private applyInventory(inventory: InventoryDto): void {
    this.inventory.set(inventory);
    const equipped = new Set(inventory.equipped.map(e => e.itemId));
    this.items.update(items => items.map(i => ({ ...i, equipped: equipped.has(i.id) })));

    // A skin equipada vai para o perfil na hora: o mapa troca a textura do jogador.
    const skinSlot = inventory.equipped.find(e => e.slot === 'Skin');
    const skin = inventory.items.find(i => i.item.id === skinSlot?.itemId)?.item.assetUrl;
    if (skin) this.auth.player.update(player => (player && player.skin !== skin ? { ...player, skin } : player));
  }
}
