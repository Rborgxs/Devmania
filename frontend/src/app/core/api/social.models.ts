export type InboxKind = 'Welcome' | 'WeekResult' | 'PetCare' | 'FriendInvite' | 'HouseInvite' | 'MentorReminder' | 'GuildInvite' | 'GuildReward' | 'TournamentCancelled' | 'TournamentPrize';
export type FriendshipStatus = 'Pending' | 'Accepted';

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
}

export interface FriendsDto {
  friends: FriendDto[];
  incoming: FriendDto[];
  outgoing: FriendDto[];
}
