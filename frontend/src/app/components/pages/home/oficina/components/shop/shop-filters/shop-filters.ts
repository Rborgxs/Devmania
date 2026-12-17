import { Component, inject } from '@angular/core';
import { ShopService } from '../../../../../../../services/shop';
import { OwnershipFilter } from '../../../../../../../models/shop-item';
import { ItemRarity } from '../../../../../../../core/api/shop.models';
import { WalletService } from '../../../../../../../services/wallet';

@Component({
  selector: 'app-shop-filters',
  standalone: true,
  imports: [],
  host: { id: 'shop-filters' },
  templateUrl: './shop-filters.html',
  styleUrl: './shop-filters.css'
})
export class ShopFilters {
  shopService = inject(ShopService);
  readonly wallet = inject(WalletService);

  ownershipOptions: { id: OwnershipFilter; label: string }[] = [
    { id: 'todos', label: 'Todos' },
    { id: 'possuidos', label: 'Possuídos' },
    { id: 'nao-possuidos', label: 'Não Possuídos' }
  ];

  onRarityChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value as ItemRarity | 'todas';
    this.shopService.activeRarity.set(value);
  }
}
