import { Component, OnInit, computed, inject } from '@angular/core';
import { ShopService } from '../../../../../../services/shop';
import { ShopItemDto } from '../../../../../../core/api/shop.models';
import { SheetPreview } from '../../../../../../shared/sheet-preview/sheet-preview';

// Guarda-roupa da Casa: as skins que o jogador tem; equipar troca o personagem na hora.
@Component({
  selector: 'app-skin-wardrobe',
  standalone: true,
  imports: [SheetPreview],
  template: `
    <div class="wardrobe">
      @if (shop.message(); as message) {
        <p class="wardrobe__message" [class.wardrobe__message--error]="message.kind === 'error'">{{ message.text }}</p>
      }
      @for (skin of skins(); track skin.id) {
        <button type="button" class="wardrobe__skin" [class.wardrobe__skin--on]="skin.equipped"
          [disabled]="skin.equipped || shop.busyItemId() !== null" (click)="equip(skin)">
          <app-sheet-preview [sheetId]="skin.assetUrl" [height]="160" [label]="skin.name"></app-sheet-preview>
          <span class="wardrobe__name">{{ skin.name }}</span>
          <span class="wardrobe__state">{{ skin.equipped ? 'Equipada' : 'Vestir' }}</span>
        </button>
      } @empty {
        <p class="wardrobe__message">Carregando suas skins…</p>
      }
      <p class="wardrobe__hint">Mais skins no Shopping, na vila.</p>
    </div>
  `,
  styles: `
    .wardrobe { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 0.75rem; }
    .wardrobe__skin {
      display: flex; flex-direction: column; align-items: center; gap: 0.3rem; padding: 0.6rem;
      background: var(--color-black); border: 2px solid var(--color-brown-second); border-radius: 6px; cursor: pointer;
      color: var(--color-yellow-secundary); font-family: var(--fonte-std);
    }
    .wardrobe__skin:hover:not(:disabled) { border-color: var(--color-yellow-primary); }
    .wardrobe__skin--on { border-color: var(--color-yellow-primary); cursor: default; }
    .wardrobe__name { font-size: 0.8rem; text-align: center; }
    .wardrobe__state { font-size: 0.7rem; color: var(--color-gray); }
    .wardrobe__message, .wardrobe__hint { grid-column: 1 / -1; font-family: var(--fonte-std); color: var(--color-gray); font-size: 0.8rem; }
    .wardrobe__message--error { color: var(--color-danger); }
  `
})
export class SkinWardrobe implements OnInit {
  readonly shop = inject(ShopService);

  readonly skins = computed(() => (this.shop.inventory()?.items ?? []).map(i => i.item).filter(item => item.slot === 'Skin'));

  ngOnInit(): void {
    this.shop.loadInventory();
  }

  equip(skin: ShopItemDto): void {
    this.shop.equip(skin);
  }
}
