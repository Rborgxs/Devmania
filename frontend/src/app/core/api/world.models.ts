// Tipos do Veterinário e da Taberna (PetService.cs, TavernPresence.cs).
import { ItemRarity, WalletDto } from './shop.models';

export interface PetDto {
  itemId: number;
  name: string;
  rarity: ItemRarity;
  assetUrl: string | null;
  hunger: number;
  happiness: number;
  /** Fome ou felicidade abaixo de 30. */
  sad: boolean;
  equipped: boolean;
  /** Quando dá para brincar de novo (nulo = já dá). */
  canPlayAt: string | null;
}

export type PetCareAction = 'Feed' | 'Play';

export interface PetCareResultDto {
  pet: PetDto;
  wallet: WalletDto;
}

/** Direções do avatar no mapa isométrico. */
export type WorldDirection = 'SE' | 'SW' | 'NE' | 'NW';

export interface AvatarAppearanceDto {
  /** Ids dos itens equipados, na ordem de desenho (sem o pet). */
  layers: number[];
  petItemId: number | null;
  petSad: boolean;
}

/** Jogador na Taberna. Posição em tiles do mapa. */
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

/** Nomes dos eventos do WorldHub. */
export const WorldEvent = {
  PlayerJoined: 'PlayerJoined',
  PlayerMoved: 'PlayerMoved',
  PlayerLeft: 'PlayerLeft'
} as const;
