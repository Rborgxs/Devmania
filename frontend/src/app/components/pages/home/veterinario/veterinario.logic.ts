import { PetDto } from '../../../../core/api/world.models';

// O backend marca triste quando fome ou felicidade fica abaixo de 30; o humor mostrado é o menor dos dois.
export const SAD_BELOW = 30;
export const HAPPY_FROM = 60;
export const FEED_COST = 5;

export type Mood = 'Feliz' | 'Bem' | 'Triste';

export function humor(pet: Pick<PetDto, 'hunger' | 'happiness'>): number {
  return Math.max(0, Math.min(100, Math.min(pet.hunger, pet.happiness)));
}

export function mood(pet: Pick<PetDto, 'hunger' | 'happiness' | 'sad'>): Mood {
  const value = humor(pet);
  if (pet.sad || value < SAD_BELOW) return 'Triste';
  return value >= HAPPY_FROM ? 'Feliz' : 'Bem';
}

export const SPECIES: Record<string, string> = {
  touro: 'Touro',
  bezerro: 'Bezerro',
  pintinho: 'Pintinho',
  cordeiro: 'Cordeiro',
  porquinho: 'Porco',
  galo: 'Galo',
  ovelha: 'Ovelha',
  peru: 'Peru',
  gato: 'Gato'
};

const SOUND: Record<string, string> = {
  touro: 'Muuu',
  bezerro: 'Méé... muu',
  pintinho: 'Piu piu',
  cordeiro: 'Mééé',
  porquinho: 'Oinc',
  galo: 'Cocoricó',
  ovelha: 'Mééé',
  peru: 'Glu glu',
  gato: 'Miau'
};

export function species(pet: Pick<PetDto, 'assetUrl'>): string {
  return SPECIES[pet.assetUrl ?? ''] ?? 'Pet';
}

// Fala do pet no balão, pelo humor.
export function petSpeech(pet: PetDto): string {
  const sound = SOUND[pet.assetUrl ?? ''] ?? 'Hm';
  if (mood(pet) === 'Triste') return pet.hunger <= pet.happiness ? `${sound}... tô com fome.` : `${sound}... quero brincar.`;
  return mood(pet) === 'Feliz' ? `${sound}! Tô ótimo!` : `${sound}. Tudo bem por aqui.`;
}

export function playCooldownMinutes(pet: Pick<PetDto, 'canPlayAt'>, now = Date.now()): number | null {
  if (!pet.canPlayAt) return null;
  const ms = Date.parse(pet.canPlayAt) - now;
  return ms > 0 ? Math.max(1, Math.ceil(ms / 60_000)) : null;
}
