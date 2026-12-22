import { RenderMode, ServerRoute } from '@angular/ssr';

const clientOnly = [
  'login',
  'cadastro',
  'batalha/**',
  'desafio-semanal/**',
  'duelo/**',
  'colocacao',
  'masmorra',
  'arena',
  'academia',
  'guilda',
  'quests/**',
  'treino/**',
  'ligas',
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
