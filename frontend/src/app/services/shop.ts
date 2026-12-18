import { Injectable, computed, inject, signal } from '@angular/core';
import { ShopApi } from '../core/api/shop-api';
import { toApiError } from '../core/api/api-error';
import { InventoryDto, ItemRarity, ItemSlot, ShopItemDto } from '../core/api/shop.models';
import { WalletService } from './wallet';

export type OwnershipFilter = 'todos' | 'possuidos' | 'nao-possuidos';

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

/**
 * Loja e inventário da Oficina sobre a API. O servidor decide preço, saldo e posse; aqui ficam
 * o catálogo carregado, os filtros e a última mensagem para o jogador.
 */
@Injectable({ providedIn: 'root' })
export class ShopService {
  private readonly api = inject(ShopApi);
  private readonly wallet = inject(WalletService);

  readonly items = signal<ShopItemDto[]>([]);
  readonly inventory = signal<InventoryDto | null>(null);
  readonly loading = signal(false);
  /** Item com uma ação (compra, equipar) em andamento. */
  readonly busyItemId = signal<number | null>(null);
  readonly message = signal<{ kind: 'success' | 'error'; text: string } | null>(null);

  readonly activeCategory = signal<ItemSlot>('Weapon');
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

  /** Itens do inventário agrupados por slot, na ordem dos slots. */
  readonly inventoryBySlot = computed(() => {
    const owned = this.inventory()?.items ?? [];
    return SLOTS.map(slot => ({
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

  purchase(item: ShopItemDto): void {
    if (item.owned || this.busyItemId() !== null) {
      return;
    }

    this.busyItemId.set(item.id);
    this.message.set(null);
    this.api.purchase(item.id).subscribe({
      next: result => {
        this.busyItemId.set(null);
        this.wallet.setBalance(result.wallet.gold, result.wallet.jewels);
        this.items.update(items => items.map(i => (i.id === item.id ? { ...i, owned: true } : i)));
        this.message.set({ kind: 'success', text: `${item.name} agora é seu. Equipe no Inventário.` });
        if (this.inventory()) {
          this.loadInventory();
        }
      },
      error: error => {
        this.busyItemId.set(null);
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

  /** O inventário devolvido manda nos indicadores "equipado" do catálogo. */
  private applyInventory(inventory: InventoryDto): void {
    this.inventory.set(inventory);
    const equipped = new Set(inventory.equipped.map(e => e.itemId));
    this.items.update(items => items.map(i => ({ ...i, equipped: equipped.has(i.id) })));
  }
}
