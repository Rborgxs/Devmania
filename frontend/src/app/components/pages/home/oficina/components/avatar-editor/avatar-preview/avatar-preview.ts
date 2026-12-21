import { Component, OnInit, computed, inject } from '@angular/core';
import { ShopService } from '../../../../../../../services/shop';
import { AuthService } from '../../../../../../../services/auth';
import { SheetPreview } from '../../../../../../../shared/sheet-preview/sheet-preview';

// A skin equipada e o pet equipado, animados.
@Component({
  selector: 'app-avatar-preview',
  standalone: true,
  imports: [SheetPreview],
  host: { id: 'avatar-preview' },
  templateUrl: './avatar-preview.html',
  styleUrl: './avatar-preview.css'
})
export class AvatarPreview implements OnInit {
  private readonly shop = inject(ShopService);
  private readonly auth = inject(AuthService);

  readonly skin = computed(() => this.auth.player()?.skin ?? null);

  readonly pet = computed(() => {
    const pet = (this.shop.inventory()?.items ?? []).map(i => i.item).find(item => item.equipped && item.slot === 'Pet');
    return pet?.assetUrl ?? null;
  });

  ngOnInit(): void {
    if (!this.shop.inventory()) this.shop.loadInventory();
  }
}
