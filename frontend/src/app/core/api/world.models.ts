// Tipos do Veterinário e da Taberna (PetService.cs, TavernPresence.cs).
import { ItemRarity, WalletDto } from './shop.models';

export interface PetDto {
  itemId: number;
  name: string;
  nickname: string | null;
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
  // Primeira entrada na sala atual ("chegou às 09:12").
  joinedAt?: string;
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
  PlayerLeft: 'PlayerLeft',
  ChatMessage: 'ChatMessage'
} as const;

export interface ChatLine {
  id: number;
  channel: string;
  userId: string;
  displayName: string;
  text: string;
  createdAt: string;
}

export interface TavernTheme {
  id: string;
  name: string;
  players: number;
}
