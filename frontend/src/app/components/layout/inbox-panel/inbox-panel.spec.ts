import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { InboxPanel } from './inbox-panel';
import { TopBar } from '../top-bar/top-bar';
import { AuthService } from '../../../services/auth';
import { PlayerMe } from '../../../core/api/api.models';
import { FriendsDto, InboxDto, InboxMessageDto } from '../../../core/api/social.models';

@Component({
  standalone: true,
  imports: [TopBar, InboxPanel],
  template: `<app-top-bar /><app-inbox-panel />`
})
class Host {}

const player: PlayerMe = {
  userId: '1', userName: 'arthur', email: 'arthur@exemplo.com', displayName: 'Arthur', bio: null,
  preferredLanguage: 'JavaScript', master: null, gold: 50, jewels: 0,
  league: { league: null, division: null, placementDone: false, ratingVisible: false, unlockedModes: [], canJoinTournaments: false },
  ratings: { fit: null, fix: null, style: null, overall: null }, streak: null, unreadInbox: 3, skin: 'cavaleiro-1'
};

const today = new Date();
const msg = (id: string, kind: InboxMessageDto['kind'], extra: Partial<InboxMessageDto> = {}): InboxMessageDto =>
  ({ id, kind, title: `Título ${id}`, body: 'Corpo', refId: null, createdAt: today.toISOString(), read: false, ...extra });

const messages = [
  msg('m1', 'FriendInvite', { refId: 'f1', title: 'Lancelot quer ser seu amigo' }),
  msg('m2', 'TournamentPrize', { amount: 25, currency: 'Jewel', title: 'Prêmio do torneio' }),
  msg('m3', 'PetCare', { title: 'Torresmo precisa de você' })
];
const inbox = (list: InboxMessageDto[], unread: number): InboxDto => ({ messages: list, unread });
const invite = { friendshipId: 'f1', userId: '2', displayName: 'Lancelot', avatarUrl: null, status: 'Pending', incoming: true, since: '' } as const;
const pendingFriends: FriendsDto = { friends: [], incoming: [invite], outgoing: [] };

describe('InboxPanel', () => {
  let http: HttpTestingController;
  let root: HTMLElement;
  let fixture: ReturnType<typeof TestBed.createComponent<Host>>;

  const inboxButton = () => root.querySelector<HTMLButtonElement>('[data-testid="open-inbox"]')!;
  const badge = () => root.querySelector('.top__badge')?.textContent?.trim() ?? null;
  const titles = () => Array.from(root.querySelectorAll('.msg__title')).map(t => t.textContent!.trim());
  const button = (text: string) => Array.from(root.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent!.trim().startsWith(text))!;

  async function open(): Promise<void> {
    inboxButton().focus();
    inboxButton().click();
    http.expectOne('/api/v1/inbox').flush(inbox(messages, 3));
    http.expectOne('/api/v1/friends').flush(pendingFriends);
    fixture.detectChanges();
    await fixture.whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    TestBed.inject(AuthService).setPlayer(player);
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Host);
    root = fixture.nativeElement;
    document.body.appendChild(root);
    fixture.detectChanges();
  });

  afterEach(() => {
    root.remove();
    http.match(() => true);
  });

  it('opens as a dialog, focuses the title and lights the button', async () => {
    await open();

    expect(root.querySelector('[role="dialog"]')?.getAttribute('aria-label')).toBe('Inbox');
    expect(document.activeElement?.classList.contains('inbox__title')).toBe(true);
    expect(inboxButton().getAttribute('aria-expanded')).toBe('true');
    expect(root.querySelector('.inbox__new')?.textContent).toContain('3 novas');
    expect(root.querySelector('.inbox__group')?.textContent).toContain('Hoje');
    expect(root.querySelector('.msg__amount')?.textContent).toContain('+25');
  });

  it('filters by category, with the pending invites count', async () => {
    await open();
    expect(button('Convites').textContent).toContain('1');

    button('Convites').click();
    fixture.detectChanges();
    expect(titles()).toEqual(['Lancelot quer ser seu amigo']);

    button('Recompensas').click();
    fixture.detectChanges();
    expect(titles()[0]).toContain('Prêmio do torneio');

    button('Avisos').click();
    fixture.detectChanges();
    expect(titles()).toEqual(['Torresmo precisa de você']);
  });

  it('accepting a friend calls the endpoint, marks as read and lowers the top bar badge', async () => {
    await open();
    expect(badge()).toBe('3');

    button('Aceitar').click();
    http.expectOne(r => r.method === 'POST' && r.url === '/api/v1/friends/f1/accept')
      .flush({ friends: [{ ...invite, status: 'Accepted' }], incoming: [], outgoing: [] } satisfies FriendsDto);
    http.expectOne(r => r.method === 'POST' && r.url === '/api/v1/inbox/m1/read')
      .flush(inbox([{ ...messages[0], read: true }, messages[1], messages[2]], 2));
    fixture.detectChanges();

    expect(badge()).toBe('2');
    expect(root.textContent).toContain('Agora vocês são amigos');
  });

  it('mark all as read clears the panel seal and the top bar badge', async () => {
    await open();

    button('Marcar todas').click();
    http.expectOne(r => r.method === 'POST' && r.url === '/api/v1/inbox/read-all')
      .flush(inbox(messages.map(m => ({ ...m, read: true })), 0));
    fixture.detectChanges();

    expect(root.querySelector('.inbox__new')).toBeNull();
    expect(badge()).toBeNull();
  });

  it('Escape closes and gives the focus back to the inbox button', async () => {
    await open();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();

    expect(root.querySelector('[role="dialog"]')).toBeNull();
    expect(document.activeElement).toBe(inboxButton());
    expect(inboxButton().getAttribute('aria-expanded')).toBe('false');
  });

  it('a click outside closes and gives the focus back to the inbox button', async () => {
    await open();

    root.querySelector<HTMLElement>('[data-testid="inbox-overlay"]')!.click();
    fixture.detectChanges();

    expect(root.querySelector('[role="dialog"]')).toBeNull();
    expect(document.activeElement).toBe(inboxButton());
  });

  it('shows the master and an invitation to train when empty', async () => {
    inboxButton().click();
    http.expectOne('/api/v1/inbox').flush(inbox([], 0));
    http.expectOne('/api/v1/friends').flush({ friends: [], incoming: [], outgoing: [] } satisfies FriendsDto);
    fixture.detectChanges();

    expect(root.textContent).toContain('Nada por aqui. Vá treinar!');
    expect(root.querySelector('.inbox__empty-portrait')).not.toBeNull();
  });
});
