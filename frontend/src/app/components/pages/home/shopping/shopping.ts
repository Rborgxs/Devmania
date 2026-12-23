import { Component, OnInit, computed, effect, inject, input, output, signal } from '@angular/core';
import { ShopItemDto } from '../../../../core/api/shop.models';
import { ShopService } from '../../../../services/shop';
import { WalletService } from '../../../../services/wallet';
import { AuthService } from '../../../../services/auth';
import { BuildingShell } from '../../../../shared/building-shell/building-shell';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';
import { PetNameDialog } from '../../../../shared/pet-name-dialog/pet-name-dialog';
import { PetFilter, RARITY_LABEL, filterPets, skinFamilies } from './shopping.logic';
import { PriceShortfall, shortfallTitle } from '../../../../shared/price/price';

export type ShoppingTab = 'skins' | 'pets';

const PET_FILTERS: { id: PetFilter; label: string }[] = [
  { id: 'all', label: 'Todos' },
  { id: 'Common', label: 'Comum' },
  { id: 'Uncommon', label: 'Incomum' },
  { id: 'Rare', label: 'Raro' },
  { id: 'mine-not', label: 'Não tenho' }
];

// Shopping: vitrine com o item escolhido e as abas Skins (3 níveis por personagem) e Animais.
@Component({
  selector: 'app-shopping',
  standalone: true,
  imports: [BuildingShell, PxIcon, SheetPreview, PetNameDialog, PriceShortfall],
  host: { '(window:resize)': 'onResize()' },
  templateUrl: './shopping.html',
  styleUrl: './shopping.css'
})
export class Shopping implements OnInit {
  // Altura da prévia da vitrine acompanha a tela: ~180 px em 720 de altura, no máximo 240 (pet a 60%).
  private readonly viewportHeight = signal(typeof window !== 'undefined' ? window.innerHeight : 900);
  readonly previewHeight = computed(() => Math.round(Math.max(150, Math.min(240, this.viewportHeight() * 0.25))));
  readonly petPreviewHeight = computed(() => Math.round(this.previewHeight() * 0.6));

  onResize(): void {
    if (typeof window !== 'undefined') this.viewportHeight.set(window.innerHeight);
  }

  readonly initialTab = input<ShoppingTab>('skins');
  readonly closed = output<void>();

  readonly shop = inject(ShopService);
  readonly wallet = inject(WalletService);
  private readonly auth = inject(AuthService);

  readonly tab = signal<ShoppingTab>('skins');
  readonly petFilter = signal<PetFilter>('all');
  readonly selectedId = signal<number | null>(null);
  // Animal à espera de um nome antes da compra.
  readonly naming = signal<ShopItemDto | null>(null);

  readonly petFilters = PET_FILTERS;
  readonly rarity = RARITY_LABEL;

  readonly ownedItems = computed(() => (this.shop.inventory()?.items ?? []).map(i => i.item));
  readonly families = computed(() => skinFamilies(this.shop.items(), this.ownedItems()));
  readonly pets = computed(() => filterPets(this.shop.items(), this.petFilter()));
  readonly allPets = computed(() => this.shop.items().filter(i => i.slot === 'Pet'));

  private readonly catalog = computed(() => [
    ...this.families().flatMap(f => f.levels.filter((l): l is ShopItemDto => l !== null)),
    ...this.allPets()
  ]);

  readonly selected = computed(() => {
    const list = this.tab() === 'skins'
      ? this.families().flatMap(f => f.levels.filter((l): l is ShopItemDto => l !== null))
      : this.pets();
    return this.catalog().find(i => i.id === this.selectedId() && list.some(l => l.id === i.id))
      ?? list.find(i => !i.owned)
      ?? list[0]
      ?? null;
  });

  readonly selectedItemId = computed(() => this.selected()?.id ?? null);

  readonly equippedSkinName = computed(() => this.ownedItems().find(i => i.slot === 'Skin' && i.equipped)?.name ?? 'sua skin');

  readonly speech = computed(() => {
    const item = this.selected();
    if (!item) return 'Bem-vindo ao Shopping! Dê uma olhada nas skins e nos animais.';
    if (item.slot === 'Pet') return `Que tal o ${item.name}? Ele vai te acompanhar pelo mapa.`;
    if (item.owned) return item.equipped ? 'Essa já está com você. Ficou ótima!' : 'Essa já é sua. Quer trocar?';
    const missing = item.price - (item.currency === 'Gold' ? this.wallet.coins() : this.wallet.jewels());
    return missing > 0 ? `${item.name}: faltam só ${missing} ${item.currency === 'Gold' ? 'de ouro' : missing === 1 ? 'joia' : 'joias'}.` : `${item.name} combina com você!`;
  });

  constructor() {
    effect(() => this.tab.set(this.initialTab()));
  }

  ngOnInit(): void {
    this.shop.message.set(null);
    this.shop.load();
    this.shop.loadInventory();
  }

  selectTab(tab: ShoppingTab): void {
    this.tab.set(tab);
    this.selectedId.set(null);
  }

  onTabKey(event: KeyboardEvent): void {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    event.preventDefault();
    const next: ShoppingTab = this.tab() === 'skins' ? 'pets' : 'skins';
    this.selectTab(next);
    (event.currentTarget as HTMLElement).parentElement?.querySelector<HTMLElement>(`[data-tab="${next}"]`)?.focus();
  }

  canAfford(item: ShopItemDto): boolean {
    return this.wallet.hasEnough(item.price, item.currency);
  }

  balanceFor(item: ShopItemDto): number {
    return item.currency === 'Gold' ? this.wallet.coins() : this.wallet.jewels();
  }

  // Tooltip do botão sem saldo: "Falta ouro: você tem 45 de 120."
  shortfall(item: ShopItemDto): string {
    return shortfallTitle(item.price, this.balanceFor(item), item.currency);
  }

  buy(item: ShopItemDto): void {
    if (item.owned || !this.canAfford(item)) return;
    if (item.slot === 'Pet') this.naming.set(item);
    else this.shop.purchase(item);
  }

  confirmPetName(nickname: string): void {
    const item = this.naming();
    this.naming.set(null);
    if (item) this.shop.purchase(item, nickname);
  }

  equip(item: ShopItemDto): void {
    if (item.owned && !item.equipped) this.shop.equip(item);
  }

  isBusy(item: ShopItemDto): boolean {
    return this.shop.busyItemId() === item.id;
  }
}
