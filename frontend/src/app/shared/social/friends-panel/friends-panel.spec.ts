import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { FriendsPanel } from './friends-panel';
import { FriendDto, FriendsDto } from '../../../core/api/social.models';

function friend(id: string, name: string, extra: Partial<FriendDto> = {}): FriendDto {
  return { friendshipId: `f-${id}`, userId: id, displayName: name, avatarUrl: null, status: 'Accepted', incoming: false, since: '2026-12-01T00:00:00Z', ...extra };
}

const LIST: FriendsDto = {
  friends: [
    friend('u2', 'NoiteDev', { presence: 'Online', where: 'Na Taberna · JavaScript', league: 'Safira', division: 2 }),
    friend('u3', 'Grunt.js', { presence: 'InDuel', league: 'Pedra', division: 1 }),
    friend('u4', 'Longe', { presence: 'Offline', lastSeenAt: new Date(Date.now() - 2 * 3600_000).toISOString() })
  ],
  incoming: [friend('u5', 'Closura', { status: 'Pending', incoming: true })],
  outgoing: [friend('u6', 'Promisio', { status: 'Pending' })]
};

describe('FriendsPanel', () => {
  let http: HttpTestingController;

  function open() {
    TestBed.configureTestingModule({ imports: [FriendsPanel] });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FriendsPanel);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/friends') && r.method === 'GET').flush(LIST);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('lists friends with league, where they are and the status square', () => {
    const { el } = open();
    const metas = Array.from(el.querySelectorAll('.friend__meta')).map(m => m.textContent!.trim());
    expect(metas).toEqual(['Safira II · Na Taberna · JavaScript', 'Pedra I · Em duelo', 'Sem liga · Offline · há 2 h']);
    expect(Array.from(el.querySelectorAll('.friend__avatar')).map(a => a.getAttribute('data-presence'))).toEqual(['Online', 'InDuel', 'Offline']);
  });

  it('disables Desafiar when offline or in a duel, and Convidar pra casa when offline', () => {
    const { el } = open();
    const rows = Array.from(el.querySelectorAll('.friend'));
    const buttons = (row: Element) => Array.from(row.querySelectorAll<HTMLButtonElement>('.icon'));
    expect(buttons(rows[0]).map(b => b.disabled)).toEqual([false, false, false]);
    expect(buttons(rows[1]).map(b => b.disabled)).toEqual([false, true, false]);
    expect(buttons(rows[2]).map(b => b.disabled)).toEqual([false, true, true]);
    expect(buttons(rows[0])[1].getAttribute('aria-label')).toBe('Desafiar NoiteDev');
  });

  function lookupResult(relation: string, friendshipId: string | null = null) {
    return {
      userName: 'zeca', guildName: 'Os Devs', relation, friendshipId,
      profile: {
        userId: 'u9', displayName: 'Zeca', bio: 'Curto recursão.', skin: 'orc-2', guildTag: 'DEV',
        league: { league: 'Rubi', division: 2, placementDone: true, ratingVisible: true, unlockedModes: ['Fit', 'Fix', 'Style'], canJoinTournaments: true },
        ratings: { fit: 900, fix: 880, style: 870, overall: 885 }, wins: 12, losses: 4, questsSolved: 30,
        streak: { current: 5, best: 9 }, master: { id: 1, name: 'Cauã' }, masterSince: '', pet: null, createdAt: ''
      }
    };
  }

  function search(fixture: ReturnType<typeof open>['fixture'], el: HTMLElement, name: string) {
    const input = el.querySelector('.add__input') as HTMLInputElement;
    input.value = name;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('.add') as HTMLFormElement).dispatchEvent(new Event('submit'));
  }

  it('searching by @name shows the profile first and only the button sends the invite', () => {
    const { fixture, el } = open();
    search(fixture, el, '@zeca');
    const req = http.expectOne(r => r.url.endsWith('/players/lookup'));
    expect(req.request.params.get('userName')).toBe('zeca');
    req.flush(lookupResult('None'));
    fixture.detectChanges();
    // Nenhum convite saiu só por buscar.
    http.expectNone(r => r.url.endsWith('/friends') && r.method === 'POST');

    const dialog = document.querySelector('app-player-lookup-dialog')!;
    expect(dialog.querySelector('#lookup-title')!.textContent).toContain('Zeca');
    expect(dialog.textContent).toContain('@zeca');
    expect(dialog.textContent).toContain('Rubi II');

    const add = Array.from(dialog.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent!.includes('Adicionar amigo'))!;
    add.click();
    const invite = http.expectOne(r => r.url.endsWith('/friends') && r.method === 'POST');
    expect(invite.request.body).toEqual({ userName: 'zeca' });
    invite.flush(LIST);
    fixture.detectChanges();
    expect(dialog.textContent).toContain('Convite enviado');
  });

  it('the profile shows the relation: friend, invite sent, or accept a received invite', () => {
    const { fixture, el } = open();
    search(fixture, el, 'zeca');
    http.expectOne(r => r.url.endsWith('/players/lookup')).flush(lookupResult('Incoming', 'f-77'));
    fixture.detectChanges();
    const accept = Array.from(document.querySelectorAll<HTMLButtonElement>('app-player-lookup-dialog button')).find(b => b.textContent!.includes('Aceitar convite'))!;
    accept.click();
    http.expectOne(r => r.url.endsWith('/friends/f-77/accept')).flush({ ...LIST, friends: [...LIST.friends, friend('u9', 'Zeca')], incoming: [] });
    fixture.detectChanges();
    expect(document.querySelector('app-player-lookup-dialog')!.textContent).toContain('Vocês já são amigos');
  });

  it('an unknown name shows the error, without a profile', () => {
    const { fixture, el } = open();
    search(fixture, el, 'ninguem');
    http.expectOne(r => r.url.endsWith('/players/lookup')).flush({ detail: 'Nenhum jogador com esse nome de usuário.', code: 'player_not_found' }, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(el.querySelector('.note[data-tone="error"]')!.textContent).toContain('Nenhum jogador');
    expect(document.querySelector('app-player-lookup-dialog')).toBeNull();
  });

  it('accepts and declines received invites, and cancels sent ones', () => {
    const { el } = open();
    expect(el.querySelector('.group__count')!.textContent!.trim()).toBe('1');
    (el.querySelector('.icon--ok') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/friends/f-u5/accept')).flush(LIST);
    http.match(r => r.url.endsWith('/inbox')).forEach(r => r.flush({ messages: [], unread: 0 }));
    (el.querySelector('.icon--no') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/friends/f-u5/decline')).flush(LIST);
    http.match(r => r.url.endsWith('/inbox')).forEach(r => r.flush({ messages: [], unread: 0 }));
    (el.querySelector('.pending .link') as HTMLButtonElement).click();
    const cancel = http.expectOne(r => r.url.endsWith('/friends/f-u6'));
    expect(cancel.request.method).toBe('DELETE');
  });

  it('in the wide variant, shows the add column and the friends column with the count', () => {
    TestBed.configureTestingModule({ imports: [FriendsPanel] });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FriendsPanel);
    fixture.componentRef.setInput('variant', 'wide');
    fixture.componentRef.setInput('inviteHidden', ['u2']);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/friends') && r.method === 'GET').flush(LIST);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('.friends--wide')).not.toBeNull();
    expect(el.querySelector('.friends__side .friends__title')!.textContent).toContain('Amigos');
    expect(el.querySelector('.friends__side .add')).not.toBeNull();
    expect(el.querySelector('.friends__main .friends__count')!.textContent!.trim()).toBe('3');
    expect(el.querySelector('.pending__meta')!.textContent).toContain('quer ser seu amigo');

    // NoiteDev já está nesta casa: sem o botão de convite.
    const rows = Array.from(el.querySelectorAll('.friend'));
    expect(rows[0].querySelectorAll('.icon').length).toBe(2);
    expect(Array.from(rows[2].querySelectorAll<HTMLButtonElement>('.icon')).map(b => b.disabled)).toEqual([false, true, true]);
  });
});
