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

export type WorldDirection = 'baixo' | 'esquerda' | 'direita' | 'cima';

// Skin e pet equipados, pelos ids do manifest do jogo.
export interface AvatarAppearanceDto {
  skin: string;
  pet: string | null;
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
