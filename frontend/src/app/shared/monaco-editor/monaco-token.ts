/**
 * Token do carregador do Monaco. Fica separado de monaco-loader.ts para que quem só injeta o
 * token (o componente e os testes) não importe o código dos workers: o loader só entra no
 * chunk que o import() dinâmico abre quando o editor aparece no navegador.
 */
import { InjectionToken } from '@angular/core';

export type Monaco = typeof import('monaco-editor');

/** Carregador do Monaco, trocado nos testes (o jsdom não roda o editor). */
export const MONACO_LOADER = new InjectionToken<() => Promise<Monaco>>('MONACO_LOADER', {
  providedIn: 'root',
  factory: () => () => import('./monaco-loader').then((m) => m.loadMonaco())
});
