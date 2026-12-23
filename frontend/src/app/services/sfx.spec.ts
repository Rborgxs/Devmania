import { TestBed } from '@angular/core/testing';
import { SFX_THROTTLE_MS, SOUND_FACTORY, SfxService, SoundOptions, SoundService } from './sfx';
import { PreferencesService } from './preferences';
import { AUDIO_CONTEXT_FACTORY } from './audio-context';
import { FakeAudioContext } from '../testing/fake-audio-context';

describe('SfxService', () => {
  function setup(fail = false) {
    const ctx = new FakeAudioContext();
    const created: SoundOptions[] = [];
    const plays: string[] = [];
    const volumes: number[] = [];
    TestBed.configureTestingModule({
      providers: [
        { provide: AUDIO_CONTEXT_FACTORY, useValue: () => ctx },
        {
          provide: SOUND_FACTORY,
          useValue: (options: SoundOptions) => {
            created.push(options);
            if (fail) return Promise.reject(new Error('sem arquivo'));
            return Promise.resolve({ play: () => plays.push(options.src[0]), volume: (v: number) => volumes.push(v) });
          }
        }
      ]
    });
    const sfx = TestBed.inject(SfxService);
    const prefs = TestBed.inject(PreferencesService);
    return { sfx, prefs, created, plays, volumes, ctx };
  }

  const flush = () => new Promise(resolve => setTimeout(resolve));

  afterEach(() => vi.useRealTimers());

  it('loads each sound once, from its own file, at the effects volume', async () => {
    const { sfx, prefs, created, plays } = setup();
    prefs.set('effects', 50);
    sfx.play('round-won');
    await flush();
    expect(created).toHaveLength(1);
    expect(created[0].src).toEqual(['/game/sfx/round-won.ogg']);
    expect(created[0].volume).toBeCloseTo(0.5);
    expect(plays).toEqual(['/game/sfx/round-won.ogg']);
  });

  it('stays quiet with effects at 0', async () => {
    const { sfx, prefs, created } = setup();
    prefs.set('effects', 0);
    sfx.play('click');
    await flush();
    expect(created).toHaveLength(0);
  });

  it('ignores the same sound inside the throttle window', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    const { sfx, plays } = setup();
    sfx.play('tick');
    sfx.play('tick');
    await flush();
    expect(plays).toHaveLength(1);
    vi.setSystemTime(Date.now() + SFX_THROTTLE_MS + 1);
    sfx.play('tick');
    await flush();
    expect(plays).toHaveLength(2);
  });

  it('turns a missing file into silence and stops trying', async () => {
    const { sfx, created } = setup(true);
    sfx.play('victory');
    await flush();
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(Date.now() + 1000);
    sfx.play('victory');
    await flush();
    expect(created).toHaveLength(1);
  });

  it('follows the effects slider on sounds already loaded', async () => {
    const { sfx, prefs, volumes } = setup();
    sfx.play('submit');
    await flush();
    prefs.set('effects', 20);
    TestBed.tick();
    await flush();
    expect(volumes.at(-1)).toBeCloseTo(0.2);
  });

  it('is the central SoundService: click, buy, error and reward come from the Kenney files', async () => {
    const { sfx, created } = setup();
    expect(sfx).toBe(TestBed.inject(SoundService));
    for (const name of ['click', 'buy', 'error', 'reward'] as const) sfx.play(name);
    await flush();
    expect(created.map(c => c.src[0])).toEqual(['/game/sfx/click.wav', '/game/sfx/test-pass.wav', '/game/sfx/test-fail.wav', '/game/sfx/round-won.ogg']);
  });

  it('open and close are short synthesized blips (rising and falling), at the effects volume', () => {
    const { sfx, prefs, ctx, created } = setup();
    prefs.set('effects', 100);
    sfx.play('open');
    expect(created).toHaveLength(0);
    const open = ctx.oscillators.map(o => o.frequency.value);
    expect(open[0]).toBeLessThan(open[1]);

    sfx.play('close');
    const close = ctx.oscillators.slice(2).map(o => o.frequency.value);
    expect(close[0]).toBeGreaterThan(close[1]);
  });

  it('mute silences every sound, files and blips, without changing the volume', async () => {
    const { sfx, prefs, ctx, created, plays } = setup();
    prefs.set('effects', 80);
    prefs.set('muted', true);
    sfx.play('click');
    sfx.play('open');
    await flush();
    expect(created).toHaveLength(0);
    expect(plays).toHaveLength(0);
    expect(ctx.oscillators).toHaveLength(0);
    expect(prefs.prefs().effects).toBe(80);

    prefs.set('muted', false);
    sfx.play('click');
    await flush();
    expect(plays).toEqual(['/game/sfx/click.wav']);
  });

  it('warms up the interface sounds without playing them, so the first click after F5 already has the sound ready', async () => {
    const { sfx, created, plays } = setup();
    sfx.warmUp();
    await flush();
    expect(created.map(c => c.src[0])).toEqual(['/game/sfx/click.wav', '/game/sfx/hover.wav', '/game/sfx/test-pass.wav', '/game/sfx/test-fail.wav', '/game/sfx/round-won.ogg']);
    expect(plays).toHaveLength(0);
    sfx.play('click');
    await flush();
    // Reaproveita o som já carregado.
    expect(created).toHaveLength(5);
    expect(plays).toEqual(['/game/sfx/click.wav']);
  });
});
