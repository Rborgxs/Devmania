import { Component, OnInit, inject } from '@angular/core';
import { ShopService } from '../../../../../../services/shop';
import { RARITY_INFO } from '../../../../../../models/shop-item';
import { ItemRarity } from '../../../../../../core/api/shop.models';

/** Inventário da Oficina: os itens por slot, com o equipado de cada um. */
@Component({
  selector: 'app-inventory',
  standalone: true,
  imports: [],
  host: { id: 'inventory' },
  templateUrl: './inventory.html',
  styleUrl: './inventory.css'
})
export class Inventory implements OnInit {
  readonly shopService = inject(ShopService);

  ngOnInit(): void {
    this.shopService.loadInventory();
  }

  rarity(rarity: ItemRarity): { label: string; slug: string } {
    return RARITY_INFO[rarity];
  }
}
