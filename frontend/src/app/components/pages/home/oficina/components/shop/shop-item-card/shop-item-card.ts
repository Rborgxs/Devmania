import { Component, computed, inject, input } from '@angular/core';
import { RARITY_INFO, SLOT_INFO, ShopService, priceLabel } from '../../../../../../../services/shop';
import { ShopItemDto } from '../../../../../../../core/api/shop.models';
import { GameManifestService } from '../../../../../../../core/game/game-manifest';
import { SheetPreview } from '../../../../../../../shared/sheet-preview/sheet-preview';

@Component({
  selector: 'app-shop-item-card',
  standalone: true,
  imports: [SheetPreview],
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
