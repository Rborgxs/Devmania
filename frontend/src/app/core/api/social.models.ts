import { League } from './api.models';
import { GameMode } from './duel.models';
export type InboxKind = 'Welcome' | 'WeekResult' | 'PetCare' | 'FriendInvite' | 'HouseInvite' | 'MentorReminder' | 'GuildInvite' | 'GuildReward' | 'TournamentCancelled' | 'TournamentPrize';
export type FriendshipStatus = 'Pending' | 'Accepted';
export type FriendPresence = 'Online' | 'InDuel' | 'Offline';

export interface InboxMessageDto {
  id: string;
  kind: InboxKind;
  title: string;
  body: string;
  refId: string | null;
  createdAt: string;
  read: boolean;
}

export interface InboxDto {
  messages: InboxMessageDto[];
  unread: number;
}

export interface FriendDto {
  friendshipId: string;
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  status: FriendshipStatus;
  incoming: boolean;
  since: string;
  // "Na Taberna · JavaScript" quando o amigo está numa sala agora.
  where?: string | null;
  league?: League | null;
  division?: number | null;
  // Só para amizades aceitas; convites pendentes vêm como Offline.
  presence?: FriendPresence;
  lastSeenAt?: string | null;
}

export interface FriendsDto {
  friends: FriendDto[];
  incoming: FriendDto[];
  outgoing: FriendDto[];
}

// ---------- Duelo amistoso entre amigos ----------

export interface FriendDuelChallengeDto {
  id: string;
  fromUserId: string;
  fromName: string;
  toUserId: string;
  toName: string;
  mode: GameMode;
  expiresAt: string;
  // "Friend"; os desafios de guilda chegam pelo mesmo evento sem esse campo.
  kind?: string;
}

export interface FriendDuelStartedDto {
  challengeId: string;
  matchId: string;
}

export interface FriendDuelDeclinedDto {
  challengeId: string;
  byUserId: string;
}
