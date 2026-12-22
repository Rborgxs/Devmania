import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { InventoryDto, ItemSlot, ItemType, PurchaseResultDto, ShopItemDto } from './shop.models';

@Injectable({ providedIn: 'root' })
export class ShopApi {
  private readonly http = inject(HttpClient);

  items(filter: { type?: ItemType; slot?: ItemSlot } = {}): Observable<ShopItemDto[]> {
    let params = new HttpParams();
    if (filter.type) params = params.set('type', filter.type);
    if (filter.slot) params = params.set('slot', filter.slot);
    return this.http.get<ShopItemDto[]>(`${API_BASE}/shop/items`, { params });
  }

  // nickname: apelido do pet comprado (1 a 20 caracteres).
  purchase(itemId: number, nickname?: string): Observable<PurchaseResultDto> {
    return this.http.post<PurchaseResultDto>(`${API_BASE}/shop/items/${itemId}/purchase`, nickname ? { nickname } : {});
  }

  inventory(): Observable<InventoryDto> {
    return this.http.get<InventoryDto>(`${API_BASE}/inventory`);
  }

  equip(slot: ItemSlot, itemId: number): Observable<InventoryDto> {
    return this.http.put<InventoryDto>(`${API_BASE}/inventory/equipment/${slot}`, { itemId });
  }

  unequip(slot: ItemSlot): Observable<InventoryDto> {
    return this.http.delete<InventoryDto>(`${API_BASE}/inventory/equipment/${slot}`);
  }
}
