// Trilhas chiptune "medievais" tocadas por código (MusicService). Cada passo é uma colcheia; 32 passos = 4 compassos.
// Notas em MIDI (69 = Lá 440 Hz); null é pausa. Bateria: 'k' bumbo, 'h' chimbal.
export type TrackName = 'vila' | 'masmorra' | 'duelo';
export type Drum = 'k' | 'h' | null;

export interface Track {
  bpm: number;
  melody: readonly (number | null)[];
  bass: readonly (number | null)[];
  drums: readonly Drum[];
}

const _ = null;
const bar = (pattern: Drum[]): Drum[] => [...pattern, ...pattern, ...pattern, ...pattern];

// Vila / mapa: Ré dórico, tranquilo.
const VILA: Track = {
  bpm: 104,
  melody: [
    74, _, 77, 79, 81, _, 79, 77,
    76, _, 74, 76, 77, _, 72, _,
    74, _, 77, 79, 81, _, 84, 83,
    81, 79, 77, 76, 74, _, _, _
  ],
  bass: [
    50, _, 57, _, 50, _, 57, _,
    48, _, 55, _, 48, _, 55, _,
    46, _, 53, _, 46, _, 53, _,
    45, _, 52, _, 45, _, 57, _
  ],
  drums: bar(['k', _, 'h', _, 'k', _, 'h', _])
};

// Masmorra / Arena: Lá menor harmônico, mais lento e escuro.
const MASMORRA: Track = {
  bpm: 88,
  melody: [
    69, _, 72, _, 76, _, 74, 72,
    71, _, 67, _, 69, _, _, _,
    65, _, 69, _, 72, _, 71, 69,
    68, _, 71, _, 69, _, _, _
  ],
  bass: [
    45, _, _, _, 52, _, _, _,
    43, _, _, _, 50, _, _, _,
    41, _, _, _, 48, _, _, _,
    40, _, _, _, 47, _, _, _
  ],
  drums: bar(['k', _, _, _, 'h', _, _, _])
};

// Duelo: Mi frígio, rápido e tenso, baixo em colcheias.
const DUELO: Track = {
  bpm: 144,
  melody: [
    76, _, 77, 76, _, 79, _, 77,
    76, _, 74, _, 76, _, _, _,
    76, _, 77, 79, _, 81, _, 83,
    84, 83, 81, 79, 77, _, 76, _
  ],
  bass: [
    40, 40, 52, 40, 40, 52, 40, 52,
    41, 41, 53, 41, 41, 53, 41, 53,
    38, 38, 50, 38, 38, 50, 38, 50,
    40, 40, 52, 40, 41, 41, 53, 41
  ],
  drums: bar(['k', 'h', 'h', 'h', 'k', 'h', 'k', 'h'])
};

export const TRACKS: Record<TrackName, Track> = { vila: VILA, masmorra: MASMORRA, duelo: DUELO };

export function midiToFrequency(note: number): number {
  return 440 * Math.pow(2, (note - 69) / 12);
}

// Trilha de cada tela: o mapa (e as construções dele) é a vila; duelo, batalha e treino, a tensa; o resto, a masmorra.
export function trackForUrl(url: string): TrackName {
  const path = url.split(/[?#]/)[0];
  if (/^\/(duelo|batalha|desafio-semanal|treino|colocacao)(\/|$)/.test(path)) return 'duelo';
  if (/^\/(mundo|login|cadastro)?(\/|$)/.test(path)) return 'vila';
  return 'masmorra';
}
