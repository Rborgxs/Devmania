import { GameMode } from './duel.models';
import { League } from './api.models';
import { FriendPresence } from './social.models';

export type GuildRole = 'Leader' | 'Officer' | 'Member';

export interface GuildSummary {
  id: string;
  name: string;
  tag: string;
  description: string | null;
  members: number;
  maxMembers: number;
  emblemIcon: string;
  emblemColor: string;
  averageLeague: League | null;
}

export interface GuildInvite {
  id: string;
  guildId: string;
  name: string;
  tag: string;
  emblemIcon: string;
  emblemColor: string;
  members: number;
  maxMembers: number;
  fromName: string;
  createdAt: string;
}

export interface GuildAvailability {
  nameTaken: boolean;
  tagTaken: boolean;
}

export interface GuildDamage {
  userId: string;
  displayName: string;
  damage: number;
}

export interface GuildMember {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  role: GuildRole;
  joinedAt: string;
  weekContributions: number;
  skin?: string | null;
  league?: League | null;
  division?: number | null;
  presence?: FriendPresence;
  isFriend?: boolean;
}

export interface GuildChallenge {
  startsAt: string;
  endsAt: string;
  goal: number;
  done: number;
  mine: number;
  reward: number;
}

export interface GuildEvent {
  id: number;
  name: string;
  enemy: string;
  description: string;
  hp: number;
  damage: number;
  myDamage: number;
  startsAt: string;
  endsAt: string;
  defeated: boolean;
  reward: number;
  top?: GuildDamage[];
}

export interface GuildDuelChallenge {
  id: string;
  fromUserId: string;
  fromName: string;
  toUserId: string;
  toName: string;
  mode: GameMode;
  expiresAt: string;
  kind?: string;
}

export interface GuildDetail {
  id: string;
  name: string;
  tag: string;
  description: string | null;
  emblemIcon?: string;
  emblemColor?: string;
  ownerId: string;
  createdAt: string;
  myRole: GuildRole;
  maxMembers: number;
  members: GuildMember[];
  challenge: GuildChallenge;
  event: GuildEvent | null;
  duels: GuildDuelChallenge[];
  myModes: GameMode[];
}

export interface MyGuild {
  guild: GuildDetail | null;
  creationCost: number;
}

export interface GuildDuelStarted {
  challengeId: string;
  matchId: string;
}

// Os mesmos ícones e cores do GuildRules no backend.
export const EMBLEM_ICONS = ['shield', 'swords', 'flame', 'trophy', 'key', 'code', 'terminal', 'gem', 'heart', 'flag', 'chest', 'map'] as const;

export const EMBLEM_COLORS: Record<string, string> = {
  azul: '#3f6fc4',
  vermelho: '#b8433a',
  verde: '#4f9a4a',
  ouro: '#c9a13a',
  roxo: '#7b52b8',
  ciano: '#3a9fae',
  laranja: '#d0773a',
  cinza: '#6f6a66'
};

// Regras do evento e do desafio da semana (iguais ao GuildRules).
export const GUILD_RULES = { hpPerMember: 300, challengePerMember: 5, easy: 10, medium: 20, hard: 40, weeklyPerLevel: 10 } as const;

export const GUILD_ROLE_LABEL: Record<GuildRole, string> = { Leader: 'Líder', Officer: 'Oficial', Member: 'Membro' };
