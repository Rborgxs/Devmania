import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { REALTIME_CHANNEL_FACTORY } from './app/core/realtime/realtime-channel';
import { MONACO_LOADER } from './app/shared/monaco-editor/monaco-token';
import { FakeRealtimeChannel } from './app/testing/fake-realtime-channel';
import { SOUND_FACTORY } from './app/services/sfx-token';
import { GSAP_LOADER } from './app/shared/motion/gsap-token';
import { AUDIO_CONTEXT_FACTORY } from './app/services/audio-context-token';

export default [
  provideHttpClient(),
  provideHttpClientTesting(),
  provideRouter([]),
  { provide: REALTIME_CHANNEL_FACTORY, useValue: () => new FakeRealtimeChannel() },
  { provide: MONACO_LOADER, useValue: () => new Promise(() => undefined) },
  // Sem áudio nem GSAP nos testes; as specs de som e de animação trocam por fakes.
  { provide: SOUND_FACTORY, useValue: () => Promise.resolve({ play: () => undefined, volume: () => undefined }) },
  { provide: GSAP_LOADER, useValue: () => Promise.resolve(null) },
  // Sem Web Audio nos testes (música e blips); as specs de som trocam por um AudioContext falso.
  { provide: AUDIO_CONTEXT_FACTORY, useValue: () => null }
];
