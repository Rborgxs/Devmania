import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PetApi } from '../../../../core/api/pet-api';
import { toApiError } from '../../../../core/api/api-error';
import { PetCareAction, PetDto } from '../../../../core/api/world.models';
import { WalletService } from '../../../../services/wallet';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';

const RARITY: Record<string, string> = {
  Common: 'Comum',
  Uncommon: 'Incomum',
  Rare: 'Rara',
  Epic: 'Épica',
  Legendary: 'Lendária',
  Mythic: 'Mítica'
};

@Component({
  selector: 'app-veterinario',
  standalone: true,
  imports: [RouterLink, SheetPreview],
  host: { id: 'veterinario' },
  templateUrl: './veterinario.html',
  styleUrl: './veterinario.css'
})
export class Veterinario implements OnInit {
  private readonly api = inject(PetApi);
  private readonly wallet = inject(WalletService);

  readonly pets = signal<PetDto[] | null>(null);
  readonly busy = signal<number | null>(null);
  readonly message = signal<{ tone: 'info' | 'error'; text: string } | null>(null);
  readonly rarity = RARITY;

  ngOnInit(): void {
    this.api.list().subscribe({
      next: pets => this.pets.set(pets),
      error: error => this.message.set({ tone: 'error', text: toApiError(error).message })
    });
  }

  care(pet: PetDto, action: PetCareAction): void {
    if (this.busy() !== null) return;
    this.busy.set(pet.itemId);
    this.message.set(null);
    this.api.care(pet.itemId, action).subscribe({
      next: result => {
        this.pets.update(list => list?.map(p => (p.itemId === pet.itemId ? result.pet : p)) ?? null);
        this.wallet.setBalance(result.wallet.gold, result.wallet.jewels);
        this.message.set({ tone: 'info', text: action === 'Feed' ? `${pet.name} comeu (−5 de ouro).` : `${pet.name} brincou!` });
        this.busy.set(null);
      },
      error: error => {
        this.message.set({ tone: 'error', text: toApiError(error).message });
        this.busy.set(null);
      }
    });
  }

  canPlay(pet: PetDto): boolean {
    return pet.canPlayAt === null || Date.parse(pet.canPlayAt) <= Date.now();
  }

  playLabel(pet: PetDto): string {
    if (this.canPlay(pet)) return 'Brincar';
    const minutes = Math.max(1, Math.ceil((Date.parse(pet.canPlayAt!) - Date.now()) / 60_000));
    return `Brincar (em ${minutes} min)`;
  }
}
