import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AUDIO_CONTEXT_FACTORY } from './audio-context-token';

export { AUDIO_CONTEXT_FACTORY } from './audio-context-token';

// Um AudioContext só para a música e os blips sintetizados. Nada roda no servidor.
@Injectable({ providedIn: 'root' })
export class AudioHub {
  private readonly factory = inject(AUDIO_CONTEXT_FACTORY);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private ctx: AudioContext | null = null;
  private failed = false;

  context(): AudioContext | null {
    if (!this.browser || this.failed) return null;
    if (!this.ctx) {
      try {
        this.ctx = this.factory();
      } catch {
        this.ctx = null;
      }
      if (!this.ctx) this.failed = true;
    }
    return this.ctx;
  }

  // Duas ou mais notas curtas em onda quadrada (abrir e fechar telas).
  blip(frequencies: readonly number[], volume: number, noteSeconds = 0.06): void {
    const ctx = this.context();
    if (!ctx || volume <= 0) return;
    if (ctx.state === 'suspended') void ctx.resume().catch(() => undefined);
    const start = ctx.currentTime;
    frequencies.forEach((frequency, i) => {
      const at = start + i * noteSeconds;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = 'square';
      osc.frequency.setValueAtTime(frequency, at);
      gain.gain.setValueAtTime(0.0001, at);
      gain.gain.linearRampToValueAtTime(volume, at + 0.005);
      gain.gain.exponentialRampToValueAtTime(0.0001, at + noteSeconds);
      osc.connect(gain).connect(ctx.destination);
      osc.start(at);
      osc.stop(at + noteSeconds + 0.02);
    });
  }
}
