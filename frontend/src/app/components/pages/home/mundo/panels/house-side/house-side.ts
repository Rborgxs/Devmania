import { Component, computed, input, output } from '@angular/core';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../../../../shared/sheet-preview/sheet-preview';

export interface HouseResident {
  userId: string;
  name: string;
  skin: string | null;
  joinedAt: string | null;
}

// Coluna esquerda da casa: sair, quem está na casa (o dono primeiro) e o convite de amigos (só para o dono).
@Component({
  selector: 'app-house-side',
  standalone: true,
  imports: [PxIcon, SheetPreview],
  templateUrl: './house-side.html',
  styleUrl: './house-side.css'
})
export class HouseSide {
  readonly ownerId = input.required<string>();
  readonly ownerName = input<string>('');
  readonly isOwner = input(false);
  readonly residents = input<HouseResident[]>([]);
  readonly leave = output<void>();
  readonly invite = output<void>();

  readonly title = computed(() => (this.isOwner() ? 'Sua casa' : `Casa de ${this.ownerName() || 'um amigo'}`));
  readonly ordered = computed(() => {
    const owner = this.ownerId();
    return [...this.residents()].sort((a, b) => {
      if (a.userId === owner) return -1;
      if (b.userId === owner) return 1;
      return (a.joinedAt ?? '').localeCompare(b.joinedAt ?? '');
    });
  });

  arrival(resident: HouseResident): string {
    if (resident.userId === this.ownerId()) return 'dono da casa';
    if (!resident.joinedAt) return 'acabou de chegar';
    const d = new Date(resident.joinedAt);
    return `chegou às ${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
  }
}
