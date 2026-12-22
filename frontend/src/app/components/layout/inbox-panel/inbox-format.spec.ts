import { FriendsDto, InboxKind, InboxMessageDto } from '../../../core/api/social.models';
import { friendInviteState, groupByDay, matchesFilter, pendingInvites, timeLabel } from './inbox-format';

// Terça, 22/12/2026, 15h (hora local).
const now = new Date(2026, 11, 22, 15, 0);
const at = (day: number, hour = 9, minute = 31) => new Date(2026, 11, day, hour, minute).toISOString();

const message = (id: string, kind: InboxKind, createdAt: string, extra: Partial<InboxMessageDto> = {}): InboxMessageDto =>
  ({ id, kind, title: id, body: '', refId: null, createdAt, read: false, ...extra });

const friend = (friendshipId: string) => ({ friendshipId, userId: 'u', displayName: 'Lancelot', avatarUrl: null, status: 'Pending', incoming: true, since: '' }) as const;

describe('inbox-format', () => {
  it('filters by kind', () => {
    expect(matchesFilter('FriendInvite', 'convites')).toBe(true);
    expect(matchesFilter('HouseInvite', 'convites')).toBe(true);
    expect(matchesFilter('GuildInvite', 'convites')).toBe(true);
    expect(matchesFilter('TournamentPrize', 'recompensas')).toBe(true);
    expect(matchesFilter('GuildReward', 'recompensas')).toBe(true);
    expect(matchesFilter('PetCare', 'avisos')).toBe(true);
    expect(matchesFilter('TournamentCancelled', 'avisos')).toBe(true);
    expect(matchesFilter('PetCare', 'convites')).toBe(false);
    expect(matchesFilter('GuildReward', 'todas')).toBe(true);
  });

  it('groups into today, this week and before, with the matching time label', () => {
    const groups = groupByDay([
      message('hoje', 'Welcome', at(22)),
      message('domingo', 'WeekResult', at(20)),
      message('quarta-passada', 'PetCare', at(16)),
      message('antiga', 'PetCare', at(15))
    ], now);

    expect(groups.map(g => [g.label, g.messages.map(m => m.id)])).toEqual([
      ['Hoje', ['hoje']],
      ['Esta semana', ['domingo', 'quarta-passada']],
      ['Antes', ['antiga']]
    ]);
    expect(timeLabel(at(22), now)).toBe('09:31');
    expect(timeLabel(at(20), now)).toBe('dom');
    expect(timeLabel(at(18, 7, 0), now)).toBe('sex');
    expect(timeLabel(at(15), now)).toBe('15/12');
  });

  it('derives the friend invite state from the friends list', () => {
    const invite = message('m', 'FriendInvite', at(22), { refId: 'f1' });
    const empty: FriendsDto = { friends: [], incoming: [], outgoing: [] };

    expect(friendInviteState(invite, { ...empty, incoming: [friend('f1')] })).toBe('pending');
    expect(friendInviteState(invite, { ...empty, friends: [{ ...friend('f1'), status: 'Accepted' }] })).toBe('accepted');
    expect(friendInviteState(invite, empty)).toBe('declined');
  });

  it('counts pending invites of every kind', () => {
    const friends: FriendsDto = { friends: [], incoming: [friend('f1')], outgoing: [] };
    const messages = [
      message('a', 'FriendInvite', at(22), { refId: 'f1' }),
      message('b', 'FriendInvite', at(22), { refId: 'f2' }),
      message('c', 'GuildInvite', at(22), { refId: 'g1' }),
      message('d', 'GuildInvite', at(22), { refId: 'g2', read: true }),
      message('e', 'HouseInvite', at(22), { refId: 'h1' }),
      message('f', 'PetCare', at(22))
    ];

    expect(pendingInvites(messages, friends)).toBe(3);
  });
});
