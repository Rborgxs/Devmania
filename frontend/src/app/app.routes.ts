import { Routes } from '@angular/router';
import { MainLayout } from './components/layout/main-layout/main-layout';
import { authGuard } from './guards/auth-guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () =>
      import('./components/pages/landing-page/landing-page').then(m => m.LandingPage)
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./components/pages/login/login').then(m => m.Login)
  },
  {
    path: 'cadastro',
    loadComponent: () =>
      import('./components/pages/signup/signup').then(m => m.Signup)
  },
  {
    path: 'batalha/:questId',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/pages/battle/battle').then(m => m.Battle)
  },
  {
    path: 'desafio-semanal/:challengeId',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/pages/battle/battle').then(m => m.Battle)
  },
  {
    path: 'quests/:questId/solucoes',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/pages/solucoes/solucoes').then(m => m.Solucoes)
  },
  {
    path: 'treino/:sessionId',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/pages/battle/battle').then(m => m.Battle)
  },
  {
    path: 'duelo/:matchId',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/pages/home/duel/duel').then(m => m.Duel)
  },
  {
    path: 'colocacao',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/pages/placement/placement').then(m => m.Placement)
  },
  {
    path: '',
    component: MainLayout,
    canActivate: [authGuard],
    children: [
      {
        path: 'masmorra',
        data: { backdrop: 'masmorra', fullBleed: true },
        loadComponent: () =>
          import('./components/pages/home/masmorra/masmorra').then(m => m.Masmorra)
      },
      {
        path: 'arena',
        data: { backdrop: 'arena' },
        loadComponent: () =>
          import('./components/pages/home/arena/arena').then(m => m.Arena)
      },
      {
        path: 'ligas',
        data: { scroll: true },
        loadComponent: () =>
          import('./components/pages/home/ligas/ligas').then(m => m.Ligas)
      },
      {
        path: 'mundo',
        data: { fullBleed: true, top: false },
        loadComponent: () =>
          import('./components/pages/home/mundo/mundo').then(m => m.Mundo)
      },
      {
        path: 'academia',
        data: { hud: false, fullBleed: true },
        loadComponent: () =>
          import('./components/pages/home/academia/academia').then(m => m.Academia)
      },
      {
        path: 'guilda',
        data: { backdrop: 'guilda' },
        loadComponent: () =>
          import('./components/pages/home/guilda/guilda').then(m => m.Guilda)
      },
      {
        path: 'veterinario',
        data: { hud: false, fullBleed: true },
        loadComponent: () =>
          import('./components/pages/home/veterinario/veterinario').then(m => m.Veterinario)
      },
      {
        path: 'oficina',
        data: { scroll: true },
        loadComponent: () =>
          import('./components/pages/home/oficina/oficina').then(m => m.Oficina)
      },
      {
        path: 'configuracoes',
        data: { backdrop: 'configuracoes' },
        loadComponent: () =>
          import('./components/pages/home/settings/settings').then(m => m.Settings)
      }
    ]
  },
  {
    path: '**',
    redirectTo: ''
  }
];