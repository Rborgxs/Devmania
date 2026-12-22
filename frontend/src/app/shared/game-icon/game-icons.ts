// Nomes dos ícones de public/game/ui/icones (folhas sem nome: iconN-1.png tem 16 px e iconN-1-2.png, 32 px).
export const GAME_ICONS = {
  chat: 12,
  eye: 9,
  lock: 10,
  flame: 13,
  shield: 4,
  bolt: 8,
  lantern: 42,
  candle: 43,
  compass: 44,
  map: 45,
  pouch: 48,
  hourglass: 49,
  scales: 50,
  search: 52,
  hammer: 54,
  gear: 55,
  letter: 62,
  beer: 67,
  food: 70,
  feather: 88,
  quill: 94,
  egg: 113
} as const;

export type GameIconName = keyof typeof GAME_ICONS;

export function gameIconUrl(name: GameIconName, size: 16 | 32 = 32): string {
  return `/game/ui/icones/icon${GAME_ICONS[name]}-1${size === 32 ? '-2' : ''}.png`;
}
