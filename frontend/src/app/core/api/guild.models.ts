import { GameMode } from './duel.models';

export type GuildRole = 'Leader' | 'Officer' | 'Member';

export interface GuildSummary {
  id: string;
  name: string;
  tag: string;
  description: string | null;
  members: number;
  maxMembers: number;
}

export interface GuildMember {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  role: GuildRole;
  joinedAt: string;
  weekContributions: number;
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
}

export interface GuildDuelChallenge {
  id: string;
  fromUserId: string;
  fromName: string;
  toUserId: string;
  toName: string;
  mode: GameMode;
  expiresAt: string;
}

export interface GuildDetail {
  id: string;
  name: string;
  tag: string;
  description: string | null;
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

export const GUILD_ROLE_LABEL: Record<GuildRole, string> = { Leader: 'Líder', Officer: 'Oficial', Member: 'Membro' };
