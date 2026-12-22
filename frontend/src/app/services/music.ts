import { DestroyRef, Injectable, PLATFORM_ID, effect, inject, signal } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { AudioHub } from './audio-context';
import { PreferencesService } from './preferences';
import { STEPS_PER_BAR, TRACKS, Track, TrackName, midiToFrequency, trackForUrl } from './music.tracks';

// Volume máximo da música (o slider vai de 0 a 100): fica atrás dos efeitos.
export const MUSIC_MAX_GAIN = 0.22;
export const FADE_SECONDS = 0.4;
// Quanto à frente o sequenciador agenda as notas, e de quanto em quanto ele acorda.
const LOOKAHEAD_SECONDS = 0.12;
const TICK_MS = 25;

// Música de fundo gerada com Web Audio (baixo, melodia e percussão leve). Começa só depois da primeira interação
// (regra de autoplay), troca de trilha com fade conforme a tela, pausa com a aba oculta e segue o slider de Música e o mudo.
@Injectable({ providedIn: 'root' })
export class MusicService {
  private readonly hub = inject(AudioHub);
  private readonly prefs = inject(PreferencesService);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  // Trilha da tela atual (mesmo antes de tocar) e se o som já começou.
  readonly track = signal<TrackName>('vila');
  readonly started = signal(false);

  private ctx: AudioContext | null = null;
  private master: GainNode | null = null;
  private noise: AudioBuffer | null = null;
  private playing: Track = TRACKS.vila;
  private step = 0;
  private nextNoteTime = 0;
  private timer: ReturnType<typeof setInterval> | null = null;
  private switchTimer: ReturnType<typeof setTimeout> | null = null;

  private readonly unlock = () => this.start();
  private readonly onVisibility = () => this.visibilityChanged();

  constructor() {
    if (!this.browser) return;
    this.track.set(trackForUrl(this.router.url));
    this.router.events.pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd)).subscribe(e => this.setTrack(trackForUrl(e.urlAfterRedirects)));

    // Autoplay: o navegador só deixa tocar depois de um gesto do jogador.
    this.document.addEventListener('pointerdown', this.unlock, { once: true });
    this.document.addEventListener('keydown', this.unlock, { once: true });
    this.document.addEventListener('visibilitychange', this.onVisibility);

    effect(() => {
      const volume = this.volume();
      if (this.ctx && this.master) this.rampTo(volume, 0.15);
    });

    inject(DestroyRef).onDestroy(() => this.stop());
  }

  // 0 com o mudo; senão, o slider de Música.
  volume(): number {
    const p = this.prefs.prefs();
    if (p.muted) return 0;
    return (Math.max(0, Math.min(100, p.music)) / 100) * MUSIC_MAX_GAIN;
  }

  setTrack(name: TrackName): void {
    if (name === this.track()) return;
    this.track.set(name);
    if (!this.ctx || !this.master) return;
    // Fade out, troca a sequência e volta com fade in.
    this.rampTo(0, FADE_SECONDS);
    if (this.switchTimer) clearTimeout(this.switchTimer);
    this.switchTimer = setTimeout(() => {
      this.switchTimer = null;
      if (!this.ctx) return;
      this.playing = TRACKS[name];
      this.step = 0;
      this.nextNoteTime = this.ctx.currentTime + 0.05;
      this.rampTo(this.volume(), FADE_SECONDS);
    }, FADE_SECONDS * 1000);
  }

  private start(): void {
    this.document.removeEventListener('pointerdown', this.unlock);
    this.document.removeEventListener('keydown', this.unlock);
    if (this.ctx) return;
    const ctx = this.hub.context();
    if (!ctx) return;
    this.ctx = ctx;
    if (ctx.state === 'suspended') void ctx.resume().catch(() => undefined);
    this.master = ctx.createGain();
    this.master.gain.setValueAtTime(0, ctx.currentTime);
    this.master.connect(ctx.destination);
    this.noise = this.makeNoise(ctx);
    this.playing = TRACKS[this.track()];
    this.step = 0;
    this.nextNoteTime = ctx.currentTime + 0.05;
    this.rampTo(this.volume(), FADE_SECONDS);
    this.timer = setInterval(() => this.schedule(), TICK_MS);
    this.started.set(true);
    if (this.document.visibilityState === 'hidden') void ctx.suspend().catch(() => undefined);
  }

  private visibilityChanged(): void {
    if (!this.ctx) return;
    if (this.document.visibilityState === 'hidden') void this.ctx.suspend().catch(() => undefined);
    else void this.ctx.resume().catch(() => undefined);
  }

  private stop(): void {
    if (this.timer) clearInterval(this.timer);
    if (this.switchTimer) clearTimeout(this.switchTimer);
    this.timer = null;
    this.document.removeEventListener('pointerdown', this.unlock);
    this.document.removeEventListener('keydown', this.unlock);
    this.document.removeEventListener('visibilitychange', this.onVisibility);
  }

  private rampTo(value: number, seconds: number): void {
    const ctx = this.ctx, master = this.master;
    if (!ctx || !master) return;
    const now = ctx.currentTime;
    master.gain.cancelScheduledValues(now);
    master.gain.setValueAtTime(master.gain.value, now);
    master.gain.linearRampToValueAtTime(value, now + seconds);
  }

  private schedule(): void {
    const ctx = this.ctx;
    if (!ctx || ctx.state !== 'running') return;
    const track = this.playing;
    const stepSeconds = 60 / track.bpm / 2;
    while (this.nextNoteTime < ctx.currentTime + LOOKAHEAD_SECONDS) {
      this.playStep(track, this.step, this.nextNoteTime, stepSeconds);
      this.nextNoteTime += stepSeconds;
      this.step = (this.step + 1) % track.melody.length;
    }
  }

  private playStep(track: Track, step: number, at: number, length: number): void {
    const melody = track.melody[step];
    const bass = track.bass[step];
    const drum = track.drums[step];
    const chord = track.chords[Math.floor(step / STEPS_PER_BAR) % track.chords.length];
    // Começo do compasso: o acorde sustentado (pad) que enche o fundo.
    if (step % STEPS_PER_BAR === 0) this.pad(chord, at, length * STEPS_PER_BAR);
    // Arpejo baixinho sobre o acorde, uma oitava acima.
    const arpNote = chord[track.arp[step % track.arp.length] % chord.length];
    this.tone('triangle', midiToFrequency(arpNote + 12), at, length * 0.8, 0.07);
    if (melody != null) this.tone('square', midiToFrequency(melody), at, length * 0.9, 0.13);
    if (bass != null) this.tone('triangle', midiToFrequency(bass), at, length * 0.95, 0.4);
    if (drum === 'k') this.kick(at);
    else if (drum === 'h') this.hat(at);
  }

  // Acorde longo: cada nota com duas ondas dente-de-serra levemente desafinadas, abafadas por um passa-baixa,
  // entrando e saindo devagar (clima de suspense).
  private pad(chord: readonly number[], at: number, length: number): void {
    const ctx = this.ctx!, out = this.master!;
    const filter = ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(900, at);
    const gain = ctx.createGain();
    gain.gain.setValueAtTime(0.0001, at);
    gain.gain.linearRampToValueAtTime(0.05, at + Math.min(0.5, length / 3));
    gain.gain.setValueAtTime(0.05, at + length * 0.75);
    gain.gain.linearRampToValueAtTime(0.0001, at + length);
    filter.connect(gain).connect(out);
    for (const note of chord) {
      for (const detune of [-7, 7]) {
        const osc = ctx.createOscillator();
        osc.type = 'sawtooth';
        osc.frequency.setValueAtTime(midiToFrequency(note), at);
        osc.detune?.setValueAtTime(detune, at);
        osc.connect(filter);
        osc.start(at);
        osc.stop(at + length + 0.05);
      }
    }
  }

  private tone(type: OscillatorType, frequency: number, at: number, length: number, level: number): void {
    const ctx = this.ctx!, out = this.master!;
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(frequency, at);
    gain.gain.setValueAtTime(0.0001, at);
    gain.gain.linearRampToValueAtTime(level, at + 0.01);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + length);
    osc.connect(gain).connect(out);
    osc.start(at);
    osc.stop(at + length + 0.02);
  }

  private kick(at: number): void {
    const ctx = this.ctx!, out = this.master!;
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(140, at);
    osc.frequency.exponentialRampToValueAtTime(45, at + 0.12);
    gain.gain.setValueAtTime(0.6, at);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.15);
    osc.connect(gain).connect(out);
    osc.start(at);
    osc.stop(at + 0.17);
  }

  private hat(at: number): void {
    const ctx = this.ctx!, out = this.master!;
    if (!this.noise) return;
    const source = ctx.createBufferSource();
    source.buffer = this.noise;
    const filter = ctx.createBiquadFilter();
    filter.type = 'highpass';
    filter.frequency.setValueAtTime(7000, at);
    const gain = ctx.createGain();
    gain.gain.setValueAtTime(0.12, at);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.05);
    source.connect(filter).connect(gain).connect(out);
    source.start(at);
    source.stop(at + 0.06);
  }

  private makeNoise(ctx: AudioContext): AudioBuffer | null {
    try {
      const buffer = ctx.createBuffer(1, Math.floor(ctx.sampleRate * 0.1), ctx.sampleRate);
      const data = buffer.getChannelData(0);
      for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
      return buffer;
    } catch {
      return null;
    }
  }
}
