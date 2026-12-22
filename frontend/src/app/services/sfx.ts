import { Injectable, PLATFORM_ID, effect, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PreferencesService } from './preferences';
import { SOUND_FACTORY, SoundHandle } from './sfx-token';

export { SOUND_FACTORY } from './sfx-token';
export type { SoundFactory, SoundHandle, SoundOptions } from './sfx-token';

// Arquivo de cada som em public/game/sfx (pacotes CC0 do Kenney). O Howler escolhe pelo formato, não pela existência:
// por isso um arquivo por som, com a extensão certa.
export const SFX_FILES = {
  hover: 'hover.wav',
  click: 'click.wav',
  'match-found': 'match-found.ogg',
  'round-start': 'round-start.wav',
  'test-pass': 'test-pass.wav',
  'test-fail': 'test-fail.wav',
  submit: 'submit.ogg',
  'round-won': 'round-won.ogg',
  'round-lost': 'round-lost.ogg',
  skip: 'skip.wav',
  tick: 'tick.wav',
  chat: 'chat.wav',
  victory: 'victory.ogg',
  defeat: 'defeat.ogg'
} as const;

export type SfxName = keyof typeof SFX_FILES;
export const SFX = Object.keys(SFX_FILES) as SfxName[];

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
        src: [`${SFX_BASE}/${SFX_FILES[name]}`],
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
