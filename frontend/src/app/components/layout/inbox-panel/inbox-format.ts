import { FriendsDto, InboxFilter, InboxKind, InboxMessageDto, KIND_FILTER } from '../../../core/api/social.models';

export type InboxGroupKey = 'hoje' | 'semana' | 'antes';

export interface InboxGroup {
  key: InboxGroupKey;
  label: string;
  messages: InboxMessageDto[];
}

const GROUP_LABELS: Record<InboxGroupKey, string> = { hoje: 'Hoje', semana: 'Esta semana', antes: 'Antes' };
const WEEKDAYS = ['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'];
const DAY_MS = 24 * 60 * 60 * 1000;

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
}

// Hoje é o dia local; esta semana, os 6 dias anteriores; o resto, antes.
export function groupOf(createdAt: string, now: Date): InboxGroupKey {
  const day = startOfDay(new Date(createdAt));
  const today = startOfDay(now);
  if (day >= today) return 'hoje';
  return today - day < 7 * DAY_MS ? 'semana' : 'antes';
}

export function groupByDay(messages: InboxMessageDto[], now: Date): InboxGroup[] {
  const groups: InboxGroup[] = (['hoje', 'semana', 'antes'] as const).map(key => ({ key, label: GROUP_LABELS[key], messages: [] }));
  for (const message of messages) {
    groups.find(g => g.key === groupOf(message.createdAt, now))!.messages.push(message);
  }
  return groups.filter(g => g.messages.length > 0);
}

const pad = (n: number) => String(n).padStart(2, '0');

// Hoje "09:31"; esta semana "dom"; antes "18/12".
export function timeLabel(createdAt: string, now: Date): string {
  const date = new Date(createdAt);
  switch (groupOf(createdAt, now)) {
    case 'hoje': return `${pad(date.getHours())}:${pad(date.getMinutes())}`;
    case 'semana': return WEEKDAYS[date.getDay()];
    default: return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}`;
  }
}

export function matchesFilter(kind: InboxKind, filter: InboxFilter): boolean {
  return filter === 'todas' || KIND_FILTER[kind] === filter;
}

export type FriendInviteState = 'pending' | 'accepted' | 'declined';

// O estado sai da lista de amigos, então continua certo depois de recarregar.
export function friendInviteState(message: InboxMessageDto, friends: FriendsDto): FriendInviteState {
  if (friends.incoming.some(f => f.friendshipId === message.refId)) return 'pending';
  if (friends.friends.some(f => f.friendshipId === message.refId)) return 'accepted';
  return 'declined';
}

export function isPendingInvite(message: InboxMessageDto, friends: FriendsDto): boolean {
  switch (message.kind) {
    case 'FriendInvite': return friendInviteState(message, friends) === 'pending';
    case 'GuildInvite': return !message.read && !!message.refId;
    case 'HouseInvite': return !message.read;
    default: return false;
  }
}

export function pendingInvites(messages: InboxMessageDto[], friends: FriendsDto): number {
  return messages.filter(m => isPendingInvite(m, friends)).length;
}
