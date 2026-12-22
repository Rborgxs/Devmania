import { InjectionToken } from '@angular/core';

// Só o token, sem classes decoradas: o arquivo de providers dos testes importa daqui.
// O AudioContext nasce sob demanda (regra de autoplay: depois de um gesto do jogador). Os testes trocam por um falso.
export const AUDIO_CONTEXT_FACTORY = new InjectionToken<() => AudioContext | null>('AUDIO_CONTEXT_FACTORY', {
  providedIn: 'root',
  factory: () => () => {
    const Ctor = typeof window !== 'undefined'
      ? window.AudioContext ?? (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext
      : undefined;
    return Ctor ? new Ctor() : null;
  }
});
