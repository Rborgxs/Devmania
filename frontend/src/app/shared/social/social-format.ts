import { FriendDto, FriendPresence } from '../../core/api/social.models';
import { GameMode } from '../../core/api/duel.models';
import { League } from '../../core/api/api.models';
import { leagueLabel } from '../league-label';

export const MODE_COLOR: Record<GameMode | 'Overall', string> = {
  Overall: '#e0b84a',
  Fit: '#6fd46f',
  Fix: '#5b8fe0',
  Style: '#a77ef0'
};

// Nome do modo na tela: o modo "Fit" do backend aparece como "Feat" para o jogador.
export const MODE_LABEL: Record<GameMode, string> = { Fit: 'Feat', Fix: 'Fix', Style: 'Style' };

export function modeLabel(mode: GameMode | string | null | undefined): string {
  return mode ? (MODE_LABEL as Record<string, string>)[mode] ?? mode : '';
}

// Liga em que cada modo libera (regra do backend: Fit desde Madeira, Fix desde Safira, Style desde Rubi).
export const MODE_UNLOCK: Record<GameMode, League> = { Fit: 'Madeira', Fix: 'Safira', Style: 'Rubi' };

// "há 5 min", "há 2 h", "há 3 dias".
export function agoLabel(iso: string, now = Date.now()): string {
  const minutes = Math.max(0, Math.floor((now - Date.parse(iso)) / 60000));
  if (minutes < 60) return minutes <= 1 ? 'agora há pouco' : `há ${minutes} min`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `há ${hours} h`;
  const days = Math.floor(hours / 24);
  return days === 1 ? 'há 1 dia' : `há ${days} dias`;
}

export function presenceOf(friend: Pick<FriendDto, 'presence'>): FriendPresence {
  return friend.presence ?? 'Offline';
}

// "Na Taberna · JavaScript", "Em duelo", "Online" ou "Offline · há 2 h".
export function whereLabel(friend: Pick<FriendDto, 'presence' | 'where' | 'lastSeenAt'>, now = Date.now()): string {
  const presence = presenceOf(friend);
  if (presence === 'InDuel') return 'Em duelo';
  if (presence === 'Online') return friend.where ?? 'Online';
  return friend.lastSeenAt ? `Offline · ${agoLabel(friend.lastSeenAt, now)}` : 'Offline';
}

export function friendLeague(friend: Pick<FriendDto, 'league' | 'division'>): string {
  return friend.league ? leagueLabel(friend.league, friend.division) : 'Sem liga';
}
