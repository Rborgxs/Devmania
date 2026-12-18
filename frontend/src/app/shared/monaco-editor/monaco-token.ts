import { InjectionToken } from '@angular/core';

export type Monaco = typeof import('monaco-editor');

export const MONACO_LOADER = new InjectionToken<() => Promise<Monaco>>('MONACO_LOADER', {
  providedIn: 'root',
  factory: () => () => import('./monaco-loader').then((m) => m.loadMonaco())
});
