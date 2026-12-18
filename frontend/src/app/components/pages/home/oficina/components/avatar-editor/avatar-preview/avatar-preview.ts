import { Component, OnInit, computed, inject } from '@angular/core';
import { ShopService } from '../../../../../../../services/shop';
import { PortraitLayer, SpritePortrait } from '../../../../mundo/world/sprite-portrait';

/**
 * O avatar real (seção 13.3): o corpo e os itens equipados, na ordem de desenho (LayerOrder), e o pet
 * equipado ao lado. Mesma arte do mapa; o que ainda não tem arte aparece provisório.
 */
@Component({
  selector: 'app-avatar-preview',
  standalone: true,
  imports: [SpritePortrait],
  host: { id: 'avatar-preview' },
  templateUrl: './avatar-preview.html',
  styleUrl: './avatar-preview.css'
})
export class AvatarPreview implements OnInit {
  private readonly shop = inject(ShopService);

  readonly layers = computed<PortraitLayer[]>(() => {
    const equipped = (this.shop.inventory()?.items ?? [])
      .map(i => i.item)
      .filter(item => item.equipped && item.slot !== 'Pet')
      .sort((a, b) => a.layerOrder - b.layerOrder);
    return [{ kind: 'body' }, ...equipped.map(item => ({ kind: 'item' as const, itemId: item.id, slot: item.slot }))];
  });

  readonly pet = computed<PortraitLayer[] | null>(() => {
    const pet = (this.shop.inventory()?.items ?? []).map(i => i.item).find(item => item.equipped && item.slot === 'Pet');
    return pet ? [{ kind: 'pet', itemId: pet.id }] : null;
  });

  ngOnInit(): void {
    if (!this.shop.inventory()) this.shop.loadInventory();
  }
}
