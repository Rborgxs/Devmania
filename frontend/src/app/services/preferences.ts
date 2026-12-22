import { Injectable, PLATFORM_ID, computed, effect, inject, linkedSignal } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { AuthService } from './auth';

export const PREFS_PREFIX = 'devmania:prefs:';

export type EditorTheme = 'masmorra' | 'pergaminho' | 'contraste';

export interface Preferences {
  music: number;
  effects: number;
  // Mudo geral: silencia música e efeitos sem mexer nos volumes.
  muted: boolean;
  fullscreen: boolean;
  editorTheme: EditorTheme;
  reduceMotion: boolean;
  largeText: boolean;
  highContrast: boolean;
}

export const MONACO_THEME: Record<EditorTheme, string> = {
  masmorra: 'vs-dark',
  pergaminho: 'vs',
  contraste: 'hc-black'
};

// Preferências que ficam só neste navegador (som, tela, editor e acessibilidade), por usuário.
@Injectable({ providedIn: 'root' })
export class PreferencesService {
  private readonly auth = inject(AuthService);
  private readonly document = inject(DOCUMENT);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly key = computed(() => {
    const id = this.auth.player()?.userId;
    return id ? `${PREFS_PREFIX}${id}` : null;
  });

  // Relido ao trocar de usuário; cada mudança é salva no navegador.
  readonly prefs = linkedSignal<Preferences>(() => this.read(this.key()));

  readonly monacoTheme = computed(() => MONACO_THEME[this.prefs().editorTheme]);
  readonly fullscreenSupported = this.browser && !!this.document.fullscreenEnabled;

  constructor() {
    if (!this.browser) return;
    effect(() => this.apply(this.prefs()));
  }

  defaults(): Preferences {
    const reduce = this.browser && typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;
    return { music: 60, effects: 80, muted: false, fullscreen: false, editorTheme: 'masmorra', reduceMotion: reduce, largeText: false, highContrast: false };
  }

  set<K extends keyof Preferences>(key: K, value: Preferences[K]): void {
    const next = { ...this.prefs(), [key]: value };
    this.prefs.set(next);
    this.write(next);
    if (key === 'fullscreen') this.toggleFullscreen(value as boolean);
  }

  // Classes e variável de escala na raiz: o CSS global reage a elas.
  private apply(p: Preferences): void {
    const root = this.document.documentElement;
    root.classList.toggle('prefs-reduce-motion', p.reduceMotion);
    root.classList.toggle('prefs-high-contrast', p.highContrast);
    root.style.setProperty('--font-scale', p.largeText ? '1.15' : '1');
  }

  private toggleFullscreen(on: boolean): void {
    if (!this.fullscreenSupported) return;
    const doc = this.document;
    const action = on && !doc.fullscreenElement ? doc.documentElement.requestFullscreen?.() : !on && doc.fullscreenElement ? doc.exitFullscreen?.() : null;
    void action?.catch(() => undefined);
  }

  private read(key: string | null): Preferences {
    const base = this.defaults();
    if (!this.browser || !key) return base;
    try {
      const raw = localStorage.getItem(key);
      const saved = raw ? (JSON.parse(raw) as Partial<Preferences>) : {};
      return { ...base, ...(saved && typeof saved === 'object' ? saved : {}) };
    } catch {
      return base;
    }
  }

  private write(p: Preferences): void {
    const key = this.key();
    if (!this.browser || !key) return;
    try {
      localStorage.setItem(key, JSON.stringify(p));
    } catch {
      // Sem espaço ou modo privado: vale só nesta visita.
    }
  }
}
