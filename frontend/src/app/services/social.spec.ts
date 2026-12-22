import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { SocialService } from './social';
import { AuthService } from './auth';
import { PlayerMe } from '../core/api/api.models';
import { FriendsDto, InboxDto } from '../core/api/social.models';

const player: PlayerMe = {
  userId: '1', userName: 'arthur', email: 'arthur@exemplo.com', displayName: 'Arthur', bio: null,
  preferredLanguage: 'JavaScript', master: null, gold: 50, jewels: 0,
  league: { league: null, division: null, placementDone: false, ratingVisible: false, unlockedModes: [], canJoinTournaments: false },
  ratings: { fit: null, fix: null, style: null, overall: null }, streak: { current: 4, best: 9 }, unreadInbox: 2, skin: 'cavaleiro-1'
};

const invite = { friendshipId: 'f1', userId: '2', displayName: 'Lancelot', avatarUrl: null, status: 'Pending', incoming: true, since: '' } as const;

const inbox = (unread: number): InboxDto => ({
  messages: [{ id: 'm1', kind: 'FriendInvite', title: 'Lancelot quer ser seu amigo', body: '', refId: 'f1', createdAt: '', read: unread === 0 }],
  unread
});

describe('SocialService', () => {
  let social: SocialService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    TestBed.inject(AuthService).setPlayer(player);
    social = TestBed.inject(SocialService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads streak and unread from the profile before the panel opens', () => {
    expect(social.streak()).toBe(4);
    expect(social.unread()).toBe(2);
  });

  it('opens on all messages and loads inbox and friends', () => {
    social.filter.set('avisos');
    social.show();
    http.expectOne('/api/v1/inbox').flush(inbox(1));
    http.expectOne('/api/v1/friends').flush({ friends: [], incoming: [invite], outgoing: [] } satisfies FriendsDto);

    expect(social.open()).toBe(true);
    expect(social.filter()).toBe('todas');
    expect(social.unread()).toBe(1);
    expect(social.friends().incoming.length).toBe(1);
  });

  it('accepting an invite refreshes friends and the unread count', () => {
    social.accept('f1');
    const accept = http.expectOne('/api/v1/friends/f1/accept');
    expect(accept.request.method).toBe('POST');
    accept.flush({ friends: [{ ...invite, status: 'Accepted' }], incoming: [], outgoing: [] } satisfies FriendsDto);
    http.expectOne('/api/v1/inbox').flush(inbox(0));

    expect(social.friends().friends[0].displayName).toBe('Lancelot');
    expect(social.unread()).toBe(0);
  });

  it('answering a friend invite from the inbox marks the message as read', () => {
    social.answerFriend(inbox(1).messages[0], true);
    http.expectOne('/api/v1/friends/f1/accept').flush({ friends: [{ ...invite, status: 'Accepted' }], incoming: [], outgoing: [] } satisfies FriendsDto);
    const read = http.expectOne('/api/v1/inbox/m1/read');
    expect(read.request.method).toBe('POST');
    read.flush(inbox(0));

    expect(social.unread()).toBe(0);
  });

  it('shows the API message when an invite fails', () => {
    social.invite('mordred', () => undefined);
    http.expectOne('/api/v1/friends').flush({ code: 'player_not_found', detail: 'Nenhum jogador com esse nome de usuário.' },
      { status: 404, statusText: 'Not Found' });

    expect(social.error()).toBe('Nenhum jogador com esse nome de usuário.');
  });
});
