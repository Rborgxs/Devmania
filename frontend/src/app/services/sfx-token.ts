import { InjectionToken } from '@angular/core';

// Só o token, sem classes decoradas: o arquivo de providers dos testes importa daqui.
export interface SoundHandle {
  play(): void;
  volume(value: number): void;
}

export interface SoundOptions {
  src: string[];
  volume: number;
  onError: () => void;
}

export type SoundFactory = (options: SoundOptions) => Promise<SoundHandle>;

// Howler carregado sob demanda: fica fora do bundle inicial e do SSR.
export const SOUND_FACTORY = new InjectionToken<SoundFactory>('SOUND_FACTORY', {
  providedIn: 'root',
  factory: () => async options => {
    const { Howl } = await import('howler');
    const howl = new Howl({ src: options.src, volume: options.volume, preload: true, onloaderror: options.onError });
    return { play: () => void howl.play(), volume: value => void howl.volume(value) };
  }
});
