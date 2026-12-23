import { Injectable, PLATFORM_ID, effect, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PreferencesService } from './preferences';
import { SOUND_FACTORY, SoundHandle } from './sfx-token';
import { AudioHub } from './audio-context';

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
  defeat: 'defeat.ogg',
  // Sons da interface (fora do duelo), com os mesmos pacotes do Kenney.
  buy: 'test-pass.wav',
  error: 'test-fail.wav',
  reward: 'round-won.ogg'
} as const;

// Abrir e fechar telas não têm arquivo adequado no pacote: viram blips curtos gerados com Web Audio.
export const SYNTH_SOUNDS = {
  open: [523.25, 783.99],
  close: [783.99, 523.25]
} as const;

export type FileSoundName = keyof typeof SFX_FILES;
export type SynthSoundName = keyof typeof SYNTH_SOUNDS;
export type SfxName = FileSoundName | SynthSoundName;
export type SoundName = SfxName;
export const SFX = [...Object.keys(SFX_FILES), ...Object.keys(SYNTH_SOUNDS)] as SfxName[];
const SYNTH_GAIN = 0.12;

// Sons da interface carregados assim que o app abre: o Howler já está pronto (e escutando o primeiro gesto para
// destravar o áudio) quando vem o primeiro clique, inclusive depois do F5. Sem isso, o 1º som saía fora do gesto e era bloqueado.
export const WARM_SOUNDS: readonly FileSoundName[] = ['click', 'hover', 'buy', 'error', 'reward'];

export const SFX_BASE = '/game/sfx';
export const SFX_THROTTLE_MS = 80;

// Volume relativo de cada som; o hover fica baixo para não cansar.
const GAIN: Partial<Record<FileSoundName, number>> = { hover: 0.35, tick: 0.6, click: 0.7, error: 0.6, buy: 0.8, reward: 0.8 };

function isSynth(name: SfxName): name is SynthSoundName {
  return name in SYNTH_SOUNDS;
}

// Central de efeitos sonoros: play('click' | 'open' | 'close' | 'buy' | 'error' | 'reward' | sons do duelo).
// Respeita o volume de Efeitos e o mudo das Configurações. Arquivo faltando ou que falhou vira silêncio.
@Injectable({ providedIn: 'root' })
export class SoundService {
  private readonly hub = inject(AudioHub);
  private readonly prefs = inject(PreferencesService);
  private readonly factory = inject(SOUND_FACTORY);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly sounds = new Map<FileSoundName, Promise<SoundHandle | null>>();
  private readonly broken = new Set<FileSoundName>();
  private readonly lastPlayed = new Map<SfxName, number>();

  constructor() {
    if (!this.browser) return;
    effect(() => {
      const master = this.master();
      for (const [name, sound] of this.sounds) void sound.then(s => s?.volume(master * (GAIN[name] ?? 1)));
    });
  }

  play(name: SfxName): void {
    if (!this.browser) return;
    const master = this.master();
    if (master <= 0) return;
    const now = Date.now();
    if (now - (this.lastPlayed.get(name) ?? -Infinity) < SFX_THROTTLE_MS) return;
    if (isSynth(name)) {
      this.lastPlayed.set(name, now);
      this.hub.blip(SYNTH_SOUNDS[name], master * SYNTH_GAIN);
      return;
    }
    if (this.broken.has(name)) return;
    this.lastPlayed.set(name, now);
    void this.load(name, master).then(sound => sound?.play());
  }

  // Pré-carrega os sons da interface (sem tocar).
  warmUp(): void {
    if (!this.browser) return;
    const volume = this.master();
    for (const name of WARM_SOUNDS) if (!this.broken.has(name)) void this.load(name, volume);
  }

  private master(): number {
    const prefs = this.prefs.prefs();
    if (prefs.muted) return 0;
    return Math.max(0, Math.min(100, prefs.effects)) / 100;
  }

  private load(name: FileSoundName, master: number): Promise<SoundHandle | null> {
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

// Nome antigo (duelo e diretiva appSfx): a mesma central.
export { SoundService as SfxService };
