import { Injectable, PLATFORM_ID, effect, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PreferencesService } from './preferences';
import { SOUND_FACTORY, SoundHandle } from './sfx-token';

export { SOUND_FACTORY } from './sfx-token';
export type { SoundFactory, SoundHandle, SoundOptions } from './sfx-token';

export const SFX = [
  'hover',
  'click',
  'match-found',
  'round-start',
  'test-pass',
  'test-fail',
  'submit',
  'round-won',
  'round-lost',
  'skip',
  'tick',
  'chat',
  'victory',
  'defeat'
] as const;

export type SfxName = (typeof SFX)[number];

export const SFX_BASE = '/game/sfx';
export const SFX_THROTTLE_MS = 80;

// Volume relativo de cada som; o hover fica baixo para não cansar.
const GAIN: Partial<Record<SfxName, number>> = { hover: 0.35, tick: 0.6, click: 0.7 };

// Efeitos sonoros do jogo. Arquivo faltando ou que falhou vira silêncio.
@Injectable({ providedIn: 'root' })
export class SfxService {
  private readonly prefs = inject(PreferencesService);
  private readonly factory = inject(SOUND_FACTORY);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly sounds = new Map<SfxName, Promise<SoundHandle | null>>();
  private readonly broken = new Set<SfxName>();
  private readonly lastPlayed = new Map<SfxName, number>();

  constructor() {
    if (!this.browser) return;
    effect(() => {
      const master = this.master();
      for (const [name, sound] of this.sounds) void sound.then(s => s?.volume(master * (GAIN[name] ?? 1)));
    });
  }

  play(name: SfxName): void {
    if (!this.browser || this.broken.has(name)) return;
    const master = this.master();
    if (master <= 0) return;
    const now = Date.now();
    if (now - (this.lastPlayed.get(name) ?? -Infinity) < SFX_THROTTLE_MS) return;
    this.lastPlayed.set(name, now);
    void this.load(name, master).then(sound => sound?.play());
  }

  private master(): number {
    return Math.max(0, Math.min(100, this.prefs.prefs().effects)) / 100;
  }

  private load(name: SfxName, master: number): Promise<SoundHandle | null> {
    let sound = this.sounds.get(name);
    if (!sound) {
      sound = this.factory({
        src: [`${SFX_BASE}/${name}.ogg`, `${SFX_BASE}/${name}.mp3`],
        volume: master * (GAIN[name] ?? 1),
        onError: () => this.broken.add(name)
      }).catch(() => {
        this.broken.add(name);
        return null;
      });
      this.sounds.set(name, sound);
    }
    return sound;
  }
}
