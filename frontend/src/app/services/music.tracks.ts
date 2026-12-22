// Trilhas chiptune "medievais" de suspense tocadas por código (MusicService). Cada passo é uma colcheia; 32 passos = 4 compassos.
// Notas em MIDI (69 = Lá 440 Hz); null é pausa. Bateria: 'k' bumbo, 'h' chimbal.
// Para a trilha ficar cheia: um acorde sustentado (pad) por compasso e um arpejo baixinho sobre ele.
export type TrackName = 'vila' | 'masmorra' | 'duelo';
export type Drum = 'k' | 'h' | null;

export interface Track {
  bpm: number;
  melody: readonly (number | null)[];
  bass: readonly (number | null)[];
  drums: readonly Drum[];
  // Um acorde por compasso (8 passos), tocado como pad e base do arpejo.
  chords: readonly (readonly number[])[];
  // Desenho do arpejo: índices das notas do acorde, um por passo (oitava acima).
  arp: readonly number[];
}

export const STEPS_PER_BAR = 8;

const _ = null;
const bars = (pattern: Drum[]): Drum[] => [...pattern, ...pattern, ...pattern, ...pattern];

// Vila / mapa: Ré menor misterioso (Dm, Si♭, Dó, Lá maior pedindo resolução).
const VILA: Track = {
  bpm: 96,
  melody: [
    74, _, 77, 79, 81, _, 79, 77,
    77, _, 74, _, 70, _, 74, _,
    76, _, 79, 76, 72, _, 76, _,
    73, _, 76, _, 81, _, 79, 76
  ],
  bass: [
    38, _, 50, _, 38, _, 45, _,
    34, _, 46, _, 34, _, 41, _,
    36, _, 48, _, 36, _, 43, _,
    33, _, 45, _, 33, 37, 40, 45
  ],
  drums: bars(['k', _, 'h', _, _, 'k', 'h', _]),
  chords: [[50, 53, 57], [46, 50, 53], [48, 52, 55], [45, 49, 52]],
  arp: [0, 1, 2, 1, 0, 2, 1, 2]
};

// Masmorra / Arena: Lá menor arrastado, com o Mi maior (dominante) e um bumbo de batimento cardíaco.
const MASMORRA: Track = {
  bpm: 78,
  melody: [
    69, _, _, 72, 71, _, 69, _,
    _, _, 65, _, 64, _, _, _,
    62, _, 65, _, 69, _, 68, _,
    _, _, 71, _, 68, _, 64, _
  ],
  bass: [
    33, _, _, _, 33, _, 40, _,
    29, _, _, _, 29, _, 36, _,
    26, _, _, _, 26, _, 33, _,
    28, _, _, _, 28, _, 32, 35
  ],
  drums: bars(['k', 'k', _, _, _, _, 'h', _]),
  chords: [[45, 48, 52], [41, 45, 48], [50, 53, 57], [52, 56, 59]],
  arp: [0, 2, 1, 2, 0, 2, 1, 2]
};

// Duelo: Mi frígio rápido e tenso, baixo em colcheias e acordes subindo meio tom (Mi m → Fá).
const DUELO: Track = {
  bpm: 140,
  melody: [
    76, _, 77, 76, _, 79, _, 77,
    76, _, 74, _, 76, _, 77, _,
    79, _, 77, 79, _, 81, _, 83,
    84, 83, 81, 79, 77, _, 76, _
  ],
  bass: [
    40, 40, 52, 40, 40, 52, 40, 52,
    41, 41, 53, 41, 41, 53, 41, 53,
    43, 43, 55, 43, 43, 55, 43, 55,
    41, 41, 53, 41, 40, 40, 52, 40
  ],
  drums: bars(['k', 'h', 'h', 'h', 'k', 'h', 'k', 'h']),
  chords: [[52, 55, 59], [53, 57, 60], [55, 59, 62], [53, 57, 60]],
  arp: [0, 1, 2, 1, 2, 1, 0, 1]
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
