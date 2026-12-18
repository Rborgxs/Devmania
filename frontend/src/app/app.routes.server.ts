import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * As páginas da área logada dependem do token, que fica no localStorage do navegador.
 * Por isso são renderizadas só no cliente; o servidor não tem como saber quem está logado.
 */
const clientOnly = [
  'login',
  'cadastro',
  'batalha/**',
  'desafio-semanal/**',
  'duelo/**',
  'colocacao',
  'solucoes-comunidade',
  'masmorra',
  'academia',
  'academia/**',
  'arena',
  'ligas',
  'taberna',
  'mundo',
  'veterinario',
  'oficina',
  'configuracoes'
];

export const serverRoutes: ServerRoute[] = [
  ...clientOnly.map(path => ({ path, renderMode: RenderMode.Client }) as ServerRoute),
  {
    path: '**',
    renderMode: RenderMode.Server
  }
];
