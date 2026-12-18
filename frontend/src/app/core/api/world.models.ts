// Tipos do Veterinário e da Taberna (PetService.cs, TavernPresence.cs).
import { ItemRarity, WalletDto } from './shop.models';

export interface PetDto {
  itemId: number;
  name: string;
  rarity: ItemRarity;
  assetUrl: string | null;
  hunger: number;
  happiness: number;
  sad: boolean;
  equipped: boolean;
  canPlayAt: string | null;
}

export type PetCareAction = 'Feed' | 'Play';

export interface PetCareResultDto {
  pet: PetDto;
  wallet: WalletDto;
}

export type WorldDirection = 'SE' | 'SW' | 'NE' | 'NW';

// O personagem é a skin do jogador; a aparência leva só o pet.
export interface AvatarAppearanceDto {
  petItemId: number | null;
  petSad: boolean;
}

export interface TavernPlayerDto {
  userId: string;
  displayName: string;
  x: number;
  y: number;
  direction: WorldDirection;
  moving: boolean;
  appearance: AvatarAppearanceDto;
}

export interface TavernMoveDto {
  userId: string;
  x: number;
  y: number;
  direction: WorldDirection;
  moving: boolean;
}

export const WorldEvent = {
  PlayerJoined: 'PlayerJoined',
  PlayerMoved: 'PlayerMoved',
  PlayerLeft: 'PlayerLeft'
} as const;
