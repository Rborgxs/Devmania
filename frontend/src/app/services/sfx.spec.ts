import { TestBed } from '@angular/core/testing';
import { SFX_THROTTLE_MS, SOUND_FACTORY, SfxService, SoundOptions } from './sfx';
import { PreferencesService } from './preferences';

describe('SfxService', () => {
  function setup(fail = false) {
    const created: SoundOptions[] = [];
    const plays: string[] = [];
    const volumes: number[] = [];
    TestBed.configureTestingModule({
      providers: [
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
    return { sfx, prefs, created, plays, volumes };
  }

  const flush = () => new Promise(resolve => setTimeout(resolve));

  afterEach(() => vi.useRealTimers());

  it('loads each sound once, from ogg with mp3 fallback, at the effects volume', async () => {
    const { sfx, prefs, created, plays } = setup();
    prefs.set('effects', 50);
    sfx.play('round-won');
    await flush();
    expect(created).toHaveLength(1);
    expect(created[0].src).toEqual(['/game/sfx/round-won.ogg', '/game/sfx/round-won.mp3']);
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
});
