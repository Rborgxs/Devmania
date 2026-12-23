import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { Location } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PetApi } from '../../../../core/api/pet-api';
import { ShopApi } from '../../../../core/api/shop-api';
import { toApiError } from '../../../../core/api/api-error';
import { PetCareAction, PetDto } from '../../../../core/api/world.models';
import { WalletService } from '../../../../services/wallet';
import { BuildingShell } from '../../../../shared/building-shell/building-shell';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { PetNameDialog } from '../../../../shared/pet-name-dialog/pet-name-dialog';
import { PriceShortfall, shortfallTitle } from '../../../../shared/price/price';
import { FEED_COST, SAD_BELOW, humor, mood, petSpeech, playCooldownMinutes, species } from './veterinario.logic';
import { SoundService } from '../../../../services/sfx';

export type VetMode = 'map' | 'route';

// Veterinário: os pets do jogador, o humor de cada um e os cuidados (alimentar, brincar, levar comigo).
@Component({
  selector: 'app-veterinario',
  standalone: true,
  imports: [BuildingShell, SheetPreview, RouterLink, PxIcon, PetNameDialog, PriceShortfall],
  host: { id: 'veterinario' },
  templateUrl: './veterinario.html',
  styleUrl: './veterinario.css'
})
export class Veterinario implements OnInit {
  readonly mode = input<VetMode>('route');
  readonly closed = output<void>();
  readonly openShop = output<void>();
  // O pet que vai com o jogador mudou: o mapa troca o pet que segue sem recarregar.
  readonly petChanged = output<{ asset: string | null; sad: boolean }>();

  private readonly api = inject(PetApi);
  private readonly shop = inject(ShopApi);
  private readonly location = inject(Location);
  readonly wallet = inject(WalletService);
  private readonly sound = inject(SoundService);

  readonly pets = signal<PetDto[] | null>(null);
  readonly selectedId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly renaming = signal(false);

  readonly sadBelow = SAD_BELOW;
  readonly feedCost = FEED_COST;
  readonly feedShortfall = computed(() => shortfallTitle(FEED_COST, this.wallet.coins()));
  readonly humor = humor;
  readonly mood = mood;
  readonly species = species;

  readonly pet = computed(() => {
    const list = this.pets() ?? [];
    return list.find(p => p.itemId === this.selectedId()) ?? list[0] ?? null;
  });

  readonly petId = computed(() => this.pet()?.itemId ?? null);

  readonly speech = computed(() => {
    const list = this.pets();
    if (list === null) return 'Deixa eu ver quem está aqui...';
    if (list.length === 0) return 'Você ainda não tem pets. Passe no Shopping, na aba Animais!';
    const sad = list.find(p => mood(p) === 'Triste');
    if (sad) return `O ${sad.nickname || sad.name} está tristinho. Uma comida e um pouco de brincadeira resolvem!`;
    return 'Todos bem cuidados! Volte de vez em quando para dar um carinho.';
  });

  readonly petLine = computed(() => {
    const pet = this.pet();
    return pet ? petSpeech(pet) : '';
  });

  readonly cooldown = computed(() => {
    const pet = this.pet();
    return pet ? playCooldownMinutes(pet) : null;
  });

  ngOnInit(): void {
    this.api.list().subscribe({
      next: pets => {
        this.pets.set(pets);
        this.selectedId.set((pets.find(p => mood(p) === 'Triste') ?? pets.find(p => p.equipped) ?? pets[0])?.itemId ?? null);
      },
      error: err => {
        this.pets.set([]);
        this.error.set(toApiError(err).message);
      }
    });
  }

  care(action: PetCareAction): void {
    const pet = this.pet();
    if (!pet || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api.care(pet.itemId, action).subscribe({
      next: result => {
        this.pets.update(list => list?.map(p => (p.itemId === pet.itemId ? result.pet : p)) ?? null);
        this.wallet.setBalance(result.wallet.gold, result.wallet.jewels);
        if (action === 'Feed') this.sound.play('buy');
        this.busy.set(false);
      },
      error: err => {
        this.sound.play('error');
        this.error.set(toApiError(err).message);
        this.busy.set(false);
      }
    });
  }

  rename(name: string): void {
    const pet = this.pet();
    if (!pet || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api.rename(pet.itemId, name).subscribe({
      next: renamed => {
        this.pets.update(list => list?.map(p => (p.itemId === pet.itemId ? renamed : p)) ?? null);
        this.renaming.set(false);
        this.busy.set(false);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.renaming.set(false);
        this.busy.set(false);
      }
    });
  }

  takeAlong(): void {
    const pet = this.pet();
    if (!pet || pet.equipped || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.shop.equip('Pet', pet.itemId).subscribe({
      next: () => {
        this.pets.update(list => list?.map(p => ({ ...p, equipped: p.itemId === pet.itemId })) ?? null);
        this.petChanged.emit({ asset: pet.assetUrl, sad: pet.sad });
        this.busy.set(false);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.busy.set(false);
      }
    });
  }

  goShop(): void {
    this.openShop.emit();
  }

  back(): void {
    if (this.mode() === 'map') this.closed.emit();
    else this.location.back();
  }
}
