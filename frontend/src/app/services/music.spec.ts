import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { Component } from '@angular/core';
import { MUSIC_MAX_GAIN, FADE_SECONDS, MusicService } from './music';
import { PreferencesService } from './preferences';
import { AUDIO_CONTEXT_FACTORY } from './audio-context';
import { FakeAudioContext } from '../testing/fake-audio-context';
import { TRACKS, trackForUrl } from './music.tracks';

@Component({ standalone: true, template: '' })
class Blank {}

describe('MusicService', () => {
  let ctx: FakeAudioContext;
  let created: number;

  function setup() {
    ctx = new FakeAudioContext();
    created = 0;
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'mundo', component: Blank }, { path: 'arena', component: Blank }, { path: 'duelo/:id', component: Blank }]),
        { provide: AUDIO_CONTEXT_FACTORY, useValue: () => (created++, ctx) }
      ]
    });
    const music = TestBed.inject(MusicService);
    const prefs = TestBed.inject(PreferencesService);
    return { music, prefs, master: () => ctx.gains[0] };
  }

  afterEach(() => vi.useRealTimers());

  it('picks the track by screen: village on the map, tense in the duel, dungeon elsewhere', () => {
    expect(trackForUrl('/mundo?predio=loja')).toBe('vila');
    expect(trackForUrl('/duelo/42')).toBe('duelo');
    expect(trackForUrl('/batalha/7')).toBe('duelo');
    expect(trackForUrl('/arena')).toBe('masmorra');
    expect(trackForUrl('/masmorra')).toBe('masmorra');
    expect(Object.keys(TRACKS)).toEqual(['vila', 'masmorra', 'duelo']);
  });

  it('does not touch audio before the first interaction (autoplay rule)', () => {
    vi.useFakeTimers();
    const { music } = setup();
    vi.advanceTimersByTime(1000);
    expect(created).toBe(0);
    expect(music.started()).toBe(false);
    expect(ctx.oscillators).toHaveLength(0);
  });

  it('starts on the first click and fades in to the Music slider volume', () => {
    vi.useFakeTimers();
    const { music, prefs, master } = setup();
    prefs.set('music', 50);
    document.dispatchEvent(new Event('pointerdown'));
    expect(music.started()).toBe(true);
    expect(created).toBe(1);
    const ramp = master().gain.events.find(e => e.kind === 'linear')!;
    expect(ramp.value).toBeCloseTo(0.5 * MUSIC_MAX_GAIN);
    expect(ramp.at).toBeCloseTo(FADE_SECONDS);

    vi.advanceTimersByTime(100);
    expect(ctx.oscillators.length).toBeGreaterThan(0);
  });

  it('fills the background: every track has a chord per bar, played as a sustained pad with an arpeggio', () => {
    for (const track of Object.values(TRACKS)) {
      expect(track.chords).toHaveLength(track.melody.length / 8);
      expect(track.bass).toHaveLength(track.melody.length);
    }
    vi.useFakeTimers();
    setup();
    document.dispatchEvent(new Event('pointerdown'));
    vi.advanceTimersByTime(100);
    const types = ctx.oscillators.map(o => o.type);
    // Pad (dente-de-serra desafinado), arpejo e baixo (triângulo).
    expect(types).toContain('sawtooth');
    expect(types).toContain('triangle');
    const pad = ctx.oscillators.filter(o => o.type === 'sawtooth');
    expect(new Set(pad.map(o => o.detune.value)).size).toBe(2);
  });

  it('follows mute and the slider', () => {
    vi.useFakeTimers();
    const { prefs, master } = setup();
    document.dispatchEvent(new Event('keydown'));
    prefs.set('muted', true);
    TestBed.tick();
    expect(master().gain.value).toBe(0);
    prefs.set('muted', false);
    prefs.set('music', 100);
    TestBed.tick();
    expect(master().gain.value).toBeCloseTo(MUSIC_MAX_GAIN);
  });

  it('changes track with a fade when the screen changes', async () => {
    vi.useFakeTimers();
    const { music, master } = setup();
    document.dispatchEvent(new Event('pointerdown'));
    await TestBed.inject(Router).navigateByUrl('/duelo/1');
    expect(music.track()).toBe('duelo');
    // Primeiro desce a 0 (fade out)...
    expect(master().gain.events.filter(e => e.kind === 'linear').at(-1)!.value).toBe(0);
    vi.advanceTimersByTime(FADE_SECONDS * 1000 + 10);
    // ...depois volta ao volume (fade in) já na trilha nova.
    expect(master().gain.events.filter(e => e.kind === 'linear').at(-1)!.value).toBeGreaterThan(0);
  });

  it('pauses while the tab is hidden and resumes when it comes back', () => {
    vi.useFakeTimers();
    setup();
    document.dispatchEvent(new Event('pointerdown'));
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');
    document.dispatchEvent(new Event('visibilitychange'));
    expect(ctx.state).toBe('suspended');
    visibility.mockReturnValue('visible');
    document.dispatchEvent(new Event('visibilitychange'));
    expect(ctx.state).toBe('running');
    visibility.mockRestore();
  });
});
