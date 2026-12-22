import { Component, DestroyRef, PLATFORM_ID, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { SocialRealtime } from '../../../services/social-realtime';
import { PxIcon } from '../../px-icon/px-icon';
import { modeLabel } from '../social-format';

// Aviso no canto quando um amigo ou membro da guilda te desafia: contagem até expirar, Aceitar e Recusar. Vale em qualquer tela.
@Component({
  selector: 'app-incoming-challenge',
  standalone: true,
  imports: [PxIcon],
  template: `
    @for (c of social.incoming(); track c.id) {
      @if (secondsLeft(c.expiresAt) > 0) {
        <section class="toast px-wood" role="alertdialog" [attr.aria-labelledby]="'ch-' + c.id">
          <app-px-icon class="toast__icon" name="swords" [size]="28" />
          <div class="toast__body">
            <p class="toast__title" [id]="'ch-' + c.id"><strong>{{ c.fromName }}</strong> te desafiou no {{ modeLabel(c.mode) }}</p>
            <p class="toast__meta">Melhor de 3 · amistoso · expira em <span class="toast__time">{{ clock(c.expiresAt) }}</span></p>
          </div>
          <div class="toast__actions">
            <button type="button" class="px-btn px-btn--green" (click)="social.accept(c)">Aceitar</button>
            <button type="button" class="px-btn" (click)="social.decline(c)">Recusar</button>
          </div>
        </section>
      }
    }
    @if (social.error(); as message) {
      <p class="toast toast--error px-wood" role="alert">{{ message }}</p>
    }
  `,
  styles: `
    :host { position: fixed; right: 24px; bottom: 120px; z-index: 95; display: grid; gap: 12px; width: min(460px, calc(100vw - 32px)); }
    .toast { display: flex; align-items: center; gap: 14px; padding: 14px 16px; margin: 0; }
    .toast__icon { color: #c9503f; }
    .toast__body { flex: 1; min-width: 0; }
    .toast__title { margin: 0; font-family: var(--font-ui); font-size: 1.1rem; color: var(--px-parchment); }
    .toast__meta { margin: 2px 0 0; font-family: var(--font-ui); font-size: 0.9rem; color: var(--px-muted); }
    .toast__time { font-family: var(--font-num); font-size: 1.15rem; color: var(--px-gold-light); }
    .toast__actions { display: grid; gap: 6px; }
    .toast--error { font-family: var(--font-ui); color: var(--px-error); }
  `
})
export class IncomingChallenge {
  readonly modeLabel = modeLabel;
  readonly social = inject(SocialRealtime);
  private readonly now = signal(Date.now());

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      const timer = setInterval(() => this.now.set(Date.now()), 1000);
      inject(DestroyRef).onDestroy(() => clearInterval(timer));
    }
  }

  secondsLeft(expiresAt: string): number {
    return Math.max(0, Math.ceil((Date.parse(expiresAt) - this.now()) / 1000));
  }

  clock(expiresAt: string): string {
    const s = this.secondsLeft(expiresAt);
    return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
  }
}
