import { Component, computed, inject, input } from '@angular/core';
import { ShopItem, RARITY_INFO, SLOT_INFO, priceLabel } from '../../../../../../../models/shop-item';
import { ShopService } from '../../../../../../../services/shop';

@Component({
  selector: 'app-shop-item-card',
  standalone: true,
  imports: [],
  templateUrl: './shop-item-card.html',
  styleUrl: './shop-item-card.css'
})
export class ShopItemCard {
  item = input.required<ShopItem>();

  shopService = inject(ShopService);

  readonly rarity = computed(() => RARITY_INFO[this.item().rarity]);
  readonly slotIcon = computed(() => SLOT_INFO[this.item().slot].icon);
  readonly price = computed(() => priceLabel(this.item()));
  readonly busy = computed(() => this.shopService.busyItemId() === this.item().id);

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
