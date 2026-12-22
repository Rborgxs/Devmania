import { DestroyRef, ElementRef, Injectable, Injector, PLATFORM_ID, afterNextRender, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PreferencesService } from '../../services/preferences';
import { GSAP_LOADER, Gsap } from './gsap-token';

export { GSAP_LOADER } from './gsap-token';
export type { Gsap, GsapLoader } from './gsap-token';

@Injectable({ providedIn: 'root' })
export class MotionService {
  private readonly prefs = inject(PreferencesService);
  private readonly loader = inject(GSAP_LOADER);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private gsap: Promise<Gsap | null> | null = null;

  enabled(): boolean {
    return this.browser && !this.prefs.prefs().reduceMotion;
  }

  // Nulo com reduzir animações ligado, no servidor ou se o GSAP não carregar.
  async load(): Promise<Gsap | null> {
    if (!this.enabled()) return null;
    this.gsap ??= this.loader().catch(() => null);
    const gsap = await this.gsap;
    return gsap && this.enabled() ? gsap : null;
  }
}

export type MotionFn = (gsap: Gsap, host: HTMLElement) => void;

export interface Motion {
  run(fn: MotionFn): Promise<boolean>;
  // Depois do próximo render: para animar o que um signal acabou de mudar.
  afterRender(fn: MotionFn): void;
}

// Animações do componente num contexto do GSAP, desfeitas quando ele sai da tela.
export function injectMotion(): Motion {
  const service = inject(MotionService);
  const host = inject(ElementRef).nativeElement as HTMLElement;
  const injector = inject(Injector);
  let context: ReturnType<Gsap['context']> | null = null;
  let destroyed = false;
  inject(DestroyRef).onDestroy(() => {
    destroyed = true;
    context?.revert();
  });
  const run = async (fn: MotionFn): Promise<boolean> => {
    if (!service.enabled()) return false;
    const gsap = await service.load();
    if (!gsap || destroyed) return false;
    context ??= gsap.context(() => undefined, host);
    context.add(() => fn(gsap, host));
    return true;
  };
  return {
    run,
    afterRender(fn) {
      if (!service.enabled() || destroyed) return;
      afterNextRender(() => void run(fn), { injector });
    }
  };
}
