import { InjectionToken } from '@angular/core';
import type { gsap as GsapApi } from 'gsap';

export type Gsap = typeof GsapApi;
export type GsapLoader = () => Promise<Gsap | null>;

// GSAP sob demanda: fora do bundle inicial e do SSR.
export const GSAP_LOADER = new InjectionToken<GsapLoader>('GSAP_LOADER', {
  providedIn: 'root',
  factory: () => () => import('gsap').then(m => m.gsap)
});
