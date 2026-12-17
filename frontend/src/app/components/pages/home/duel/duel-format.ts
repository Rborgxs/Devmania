import { Difficulty } from '../../../../core/api/api.models';

/** mm:ss a partir de milissegundos (nulo vira "--:--"). */
export function formatClock(ms: number | null): string {
  if (ms === null) return '--:--';
  const total = Math.ceil(ms / 1000);
  const minutes = Math.floor(total / 60);
  const seconds = total % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}

export function difficultyLabel(difficulty: Difficulty | null | undefined): string {
  switch (difficulty) {
    case 'Easy':
      return 'Fácil';
    case 'Medium':
      return 'Médio';
    case 'Hard':
      return 'Difícil';
    default:
      return '';
  }
}

/** O servidor manda caminhos relativos ("assets/characters/..."); a tela usa a raiz do site. */
export function avatarSrc(url: string | null | undefined): string {
  if (!url) return '/assets/icons/mainavatar.png';
  return url.startsWith('/') || url.startsWith('http') ? url : `/${url}`;
}

/** Cenário de fundo pela liga da partida (BackgroundId do servidor). */
export function backgroundSrc(backgroundId: string): string {
  switch (backgroundId) {
    case 'madeira':
      return '/assets/backgrounds/wood_bg.jpeg';
    case 'pedra':
      return '/assets/backgrounds/stone_bg.jpeg';
    case 'safira':
    case 'rubi':
      return '/assets/backgrounds/stonewall_bg.jpeg';
    default:
      return '/assets/backgrounds/wall_bg.jpeg';
  }
}
