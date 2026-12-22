import { Component, computed, inject, input } from '@angular/core';
import { RARITY_INFO, SLOT_INFO, ShopService, priceLabel } from '../../../../../../../services/shop';
import { ShopItemDto } from '../../../../../../../core/api/shop.models';
import { GameManifestService } from '../../../../../../../core/game/game-manifest';
import { SheetPreview } from '../../../../../../../shared/sheet-preview/sheet-preview';
import { WalletService } from '../../../../../../../services/wallet';
import { PriceShortfall, formatPrice, shortfallTitle } from '../../../../../../../shared/price/price';

@Component({
  selector: 'app-shop-item-card',
  standalone: true,
  imports: [SheetPreview, PriceShortfall],
  templateUrl: './shop-item-card.html',
  styleUrl: './shop-item-card.css'
})
export class ShopItemCard {
  item = input.required<ShopItemDto>();

  shopService = inject(ShopService);
  private readonly manifest = inject(GameManifestService);

  readonly rarity = computed(() => RARITY_INFO[this.item().rarity]);
  readonly slotIcon = computed(() => SLOT_INFO[this.item().slot].icon);
  readonly price = computed(() => priceLabel(this.item()));
  readonly busy = computed(() => this.shopService.busyItemId() === this.item().id);
  readonly hasSheet = computed(() => !!this.manifest.sheet(this.item().assetUrl));
  private readonly wallet = inject(WalletService);
  readonly balance = computed(() => (this.item().currency === 'Gold' ? this.wallet.coins() : this.wallet.jewels()));
  readonly realPrice = computed(() => formatPrice(this.item().price, this.item().currency));
  readonly shortfall = computed(() => shortfallTitle(this.item().price, this.balance(), this.item().currency));

  canAfford(): boolean {
    return this.shopService.canAfford(this.item());
  }

  onActionClick(): void {
    const item = this.item();
    if (item.equipped) {
      this.shopService.unequip(item.slot);
    } else if (item.owned) {
      this.shopService.equip(item);
    } else {
      this.shopService.purchase(item);
    }
  }
}
