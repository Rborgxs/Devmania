import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { Guilda } from './guilda';
import { memberActions } from './members-tab/members-tab';
import { AuthService } from '../../../../services/auth';
import { WalletService } from '../../../../services/wallet';
import { PlayerMe } from '../../../../core/api/api.models';
import { GuildDetail, GuildMember, MyGuild } from '../../../../core/api/guild.models';
import { REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../testing/fake-realtime-channel';

const ME = 'u1';
const future = new Date(Date.now() + 3 * 86400000).toISOString();

function member(userId: string, displayName: string, extra: Partial<GuildMember> = {}): GuildMember {
  return { userId, displayName, avatarUrl: null, role: 'Member', joinedAt: '2026-12-20T00:00:00Z', weekContributions: 0, presence: 'Offline', ...extra };
}

const MEMBERS: GuildMember[] = [
  member(ME, 'Arthur', { role: 'Leader', presence: 'Online', league: 'Safira', division: 3 }),
  member('u2', 'Morgana', { role: 'Officer', presence: 'Online', isFriend: true }),
  member('u3', 'Grunt', { presence: 'InDuel' }),
  member('u4', 'Longe', { presence: 'Offline' })
];

function detail(overrides: Partial<GuildDetail> = {}): GuildDetail {
  return {
    id: 'g1',
    name: 'Ordem do Ponto e Vírgula',
    tag: 'OPV',
    description: null,
    emblemIcon: 'shield',
    emblemColor: 'azul',
    ownerId: ME,
    createdAt: '2026-12-20T00:00:00Z',
    myRole: 'Leader',
    maxMembers: 20,
    members: MEMBERS,
    // 4 membros: chefe com 1200 de vida e desafio de 20 quests.
    challenge: { startsAt: '2026-12-20T03:00:00Z', endsAt: future, goal: 20, done: 13, mine: 4, reward: 30 },
    event: {
      id: 1, name: 'O Fantasma do Null', enemy: 'fantasma', description: 'Boo.', hp: 1200, damage: 300, myDamage: 100,
      startsAt: '2026-12-20T03:00:00Z', endsAt: future, defeated: false, reward: 50,
      top: [{ userId: 'u2', displayName: 'Morgana', damage: 200 }, { userId: ME, displayName: 'Arthur', damage: 100 }]
    },
    duels: [],
    myModes: ['Fit'],
    ...overrides
  };
}

const withGuild = (guild: GuildDetail | null): MyGuild => ({ guild, creationCost: 100 });

describe('Guilda', () => {
  let http: HttpTestingController;
  let channel: FakeRealtimeChannel;

  beforeEach(() => {
    channel = new FakeRealtimeChannel();
    TestBed.configureTestingModule({
      imports: [Guilda],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }
      ]
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).player.set({ userId: ME } as PlayerMe);
  });

  async function open(mine: MyGuild) {
    const fixture = TestBed.createComponent(Guilda);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(mine);
    if (mine.guild) {
      http.expectOne(r => r.url.endsWith('/guilds/chat')).flush([]);
    } else {
      fixture.detectChanges();
      http.expectOne(r => r.url.endsWith('/guilds/invites')).flush([]);
      http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'GET').flush([]);
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  function tab(el: HTMLElement, label: string) {
    return Array.from(el.querySelectorAll<HTMLButtonElement>('[role="tab"]')).find(t => t.textContent!.trim() === label)!;
  }

  it('shows the emblem, the name with the tag and the Chat | Evento | Membros tabs, with Chat by default', async () => {
    const { el } = await open(withGuild(detail()));
    expect(el.querySelector('.guild__name')!.textContent).toContain('Ordem do Ponto e Vírgula');
    expect(el.querySelector('.guild__tag')!.textContent).toBe('[OPV]');
    expect(el.querySelector('app-guild-emblem [role="img"]')!.getAttribute('aria-label')).toContain('OPV');
    expect(Array.from(el.querySelectorAll('[role="tab"]')).map(t => t.textContent!.trim())).toEqual(['Chat', 'Evento', 'Membros']);
    expect(tab(el, 'Chat').getAttribute('aria-selected')).toBe('true');
    expect(el.querySelector('.chat__title')!.textContent).toBe('Chat da guilda');
    expect((el.querySelector('.chat__input') as HTMLInputElement).placeholder).toBe('Mensagem para a guilda...');
  });

  it('the hall shows only who is online, with the Online N/M count', async () => {
    const { el } = await open(withGuild(detail()));
    expect(el.querySelector('.hall__count')!.textContent!.replace(/\s+/g, ' ')).toContain('Online 3/4');
    expect(Array.from(el.querySelectorAll('.hall__name')).map(n => n.textContent!.trim())).toEqual(['Arthur', 'Morgana', 'Grunt']);
  });

  it('clicking a friend in the hall opens the friend profile, and a non-friend the simple card', async () => {
    const { fixture, el } = await open(withGuild(detail()));
    (el.querySelectorAll<HTMLButtonElement>('.hall__member')[2]).click();
    fixture.detectChanges();
    expect(el.querySelector('.member-card__name')!.textContent).toBe('Grunt');
    expect(el.querySelector('.member-card__meta')!.textContent).toContain('Membro · Sem liga');

    fixture.componentInstance.profileOf.set(null);
    fixture.detectChanges();
    (el.querySelectorAll<HTMLButtonElement>('.hall__member')[1]).click();
    fixture.detectChanges();
    expect(el.querySelector('app-friend-profile-dialog')).not.toBeNull();
    http.match(r => r.url.endsWith('/players/u2/profile'));
  });

  it('receives the clan chat through the hub, colors the leader and sends through it', async () => {
    const { fixture, el } = await open(withGuild(detail()));
    channel.emit('ChatMessage', { id: 1, channel: 'guild:g1', userId: ME, displayName: 'Arthur', text: 'oi, clã', createdAt: '2026-12-22T12:00:00Z' });
    fixture.detectChanges();
    expect(el.querySelector('.msg__text')!.textContent).toBe('oi, clã');
    expect(el.querySelector('.msg__badge')!.textContent).toBe('Líder');

    fixture.componentInstance.sendChat('olá');
    expect(channel.calls('SendChat')[0].args).toEqual(['olá']);
  });

  it('the event bars come from the members (300 of life and 5 quests each) and reload when the tab opens', async () => {
    const { fixture, el } = await open(withGuild(detail()));
    tab(el, 'Evento').click();
    http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(withGuild(detail()));
    fixture.detectChanges();

    const bars = Array.from(el.querySelectorAll('[role="progressbar"]'));
    expect(bars.map(b => [b.getAttribute('aria-valuenow'), b.getAttribute('aria-valuemax')])).toEqual([['900', '1200'], ['13', '20']]);
    expect(el.querySelector('.num--hp')!.textContent).toBe('900/1200');
    expect(el.textContent).toContain('Você: 4/5');
    expect(Array.from(el.querySelectorAll('.top__name')).map(n => n.textContent)).toEqual(['Morgana', 'Arthur']);
    expect(el.querySelector('.guaranteed')).toBeNull();
  });

  it('shows "Recompensa garantida" when the boss fell or the goal was met', async () => {
    const done = detail({ challenge: { ...detail().challenge, done: 20 } });
    const { fixture, el } = await open(withGuild(done));
    tab(el, 'Evento').click();
    http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(withGuild(done));
    fixture.detectChanges();
    expect(el.querySelector('.guaranteed')!.textContent).toContain('Recompensa garantida');
  });

  it('a GuildProgress from the hub reloads the guild after the debounce', async () => {
    await open(withGuild(detail()));
    vi.useFakeTimers();
    try {
      channel.emit('GuildProgress', { guildId: 'g1' });
      channel.emit('GuildPresence', { userId: 'u2' });
      vi.advanceTimersByTime(1000);
      http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(withGuild(detail()));
    } finally {
      vi.useRealTimers();
    }
  });

  it('role menu: the leader sees every action, the officer only kicks members, a member none', () => {
    const officer = member('u2', 'Morgana', { role: 'Officer' });
    const plain = member('u3', 'Grunt');
    expect(memberActions('Leader', ME, plain)).toEqual(['promote', 'transfer', 'kick']);
    expect(memberActions('Leader', ME, officer)).toEqual(['demote', 'transfer', 'kick']);
    expect(memberActions('Leader', ME, member(ME, 'Arthur', { role: 'Leader' }))).toEqual([]);
    expect(memberActions('Officer', 'u2', plain)).toEqual(['kick']);
    expect(memberActions('Officer', 'u2', member('u9', 'Outro', { role: 'Officer' }))).toEqual([]);
    expect(memberActions('Member', 'u3', officer)).toEqual([]);
  });

  it('members tab: Duelar is off for me, offline and in-duel members, and kicking asks first', async () => {
    const { fixture, el } = await open(withGuild(detail()));
    tab(el, 'Membros').click();
    fixture.detectChanges();

    const rows = Array.from(el.querySelectorAll('.row'));
    expect(rows[0].querySelector('.row__name')!.textContent).toContain('(você)');
    expect(rows.map(r => (r.querySelector('.row__duel') as HTMLButtonElement).disabled)).toEqual([true, false, true, true]);
    expect(rows[0].querySelector('.menu__toggle')).toBeNull();
    expect(el.textContent).toContain('Duelos entre membros não valem rating, bits nem ouro.');

    (rows[2].querySelector('.menu__toggle') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(Array.from(el.querySelectorAll('.menu__item')).map(i => i.textContent!.trim())).toEqual(['Promover a oficial', 'Passar liderança', 'Expulsar']);
    (Array.from(el.querySelectorAll<HTMLButtonElement>('.menu__item')).at(-1)!).click();
    fixture.detectChanges();
    expect(el.querySelector('#guild-confirm-title')!.textContent).toContain('Expulsar Grunt?');
    http.expectNone(r => r.url.includes('/guilds/members/'));

    (Array.from(el.querySelectorAll<HTMLButtonElement>('.confirm__actions .px-btn')).at(-1)!).click();
    const kick = http.expectOne(r => r.url.endsWith('/guilds/members/u3'));
    expect(kick.request.method).toBe('DELETE');
  });

  it('an officer only sees the kick action on members, and a member sees no menu nor invite', async () => {
    const asOfficer = detail({ myRole: 'Officer', members: [member(ME, 'Arthur', { role: 'Officer', presence: 'Online' }), member('u5', 'Líder', { role: 'Leader' }), member('u6', 'Novato')] });
    const { fixture, el } = await open(withGuild(asOfficer));
    tab(el, 'Membros').click();
    fixture.detectChanges();
    expect(el.querySelectorAll('.menu__toggle').length).toBe(1);
    expect(el.querySelector('.invite')).not.toBeNull();

    fixture.componentInstance.mine.set(withGuild(detail({ myRole: 'Member' })));
    fixture.detectChanges();
    expect(el.querySelectorAll('.menu__toggle').length).toBe(0);
    expect(el.querySelector('.invite')).toBeNull();
  });

  it('invites by user name and shows the API error', async () => {
    const { fixture, el } = await open(withGuild(detail()));
    tab(el, 'Membros').click();
    fixture.detectChanges();
    const input = el.querySelector('.invite__input') as HTMLInputElement;
    input.value = '@zeca';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('.invite') as HTMLFormElement).dispatchEvent(new Event('submit'));
    const req = http.expectOne(r => r.url.endsWith('/guilds/invites') && r.method === 'POST');
    expect(req.request.body).toEqual({ userName: 'zeca' });
    req.flush({ title: 'Esse jogador já está numa guilda.' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(el.querySelector('.note--error')!.textContent).toContain('já está numa guilda');
  });

  it('the leader with other members cannot leave and sees why', async () => {
    const { fixture, el } = await open(withGuild(detail()));
    tab(el, 'Membros').click();
    fixture.detectChanges();
    (el.querySelector('.footer .link') as HTMLButtonElement).click();
    fixture.detectChanges();
    http.expectNone(r => r.url.endsWith('/guilds/leave'));
    expect(el.querySelector('.note--error')!.textContent).toBe('Passe a liderança para outro membro antes de sair.');
  });

  it('without a guild: creating shows the real price, off without 100 gold, and on with the gold sends the emblem', async () => {
    const { fixture, el } = await open(withGuild(null));
    const wallet = TestBed.inject(WalletService);
    wallet.setBalance(40);
    const none = fixture.debugElement.query(d => d.name === 'app-guild-none').componentInstance;
    none.setName('Os Devs');
    none.setTag('dev');
    none.color.set('vermelho');
    fixture.detectChanges();
    const submit = el.querySelector('.create__submit') as HTMLButtonElement;
    expect(submit.disabled).toBe(true);
    expect(submit.textContent).toContain('Criar guilda · 100 de ouro');
    expect(submit.title).toBe('Falta ouro: você tem 40 de 100.');
    expect(el.querySelector('.create__buy .price-shortfall__balance')!.textContent).toBe('40 de ouro');

    wallet.setBalance(150);
    fixture.detectChanges();
    expect(submit.disabled).toBe(false);
    none.create();
    const req = http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'POST');
    expect(req.request.body).toEqual({ name: 'Os Devs', tag: 'DEV', description: '', emblemIcon: 'shield', emblemColor: 'vermelho' });
    req.flush(withGuild(detail()));
    http.expectOne(r => r.url.endsWith('/guilds/chat')).flush([]);
    expect(wallet.coins()).toBe(50);
    expect(fixture.componentInstance.guild()?.tag).toBe('OPV');
  });

  it('without a guild: accepting an invite loads the guild and joins the hub group', async () => {
    const fixture = TestBed.createComponent(Guilda);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(withGuild(null));
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/guilds/invites')).flush([
      { id: 'i1', guildId: 'g1', name: 'Ordem do Ponto e Vírgula', tag: 'OPV', emblemIcon: 'shield', emblemColor: 'azul', members: 6, maxMembers: 20, fromName: 'Luna', createdAt: '2026-12-22T00:00:00Z' }
    ]);
    http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'GET').flush([]);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.card__meta')!.textContent).toContain('convite de Luna');

    (el.querySelector('.card__ok') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/guilds/invites/i1/accept')).flush(withGuild(detail()));
    http.expectOne(r => r.url.endsWith('/guilds/chat')).flush([]);
    fixture.detectChanges();
    expect(el.querySelector('.guild__name')).not.toBeNull();
    expect(channel.calls('Rejoin').length).toBeGreaterThanOrEqual(1);
  });

  it('without a guild: "Procurar guildas" and "Criar guilda" side by side, and no invites block without invites', async () => {
    const { el } = await open(withGuild(null));
    const grid = el.querySelector<HTMLElement>('.none__grid')!;
    const columns = Array.from(grid.children).map(c => c.querySelector('.block__head')!.textContent!.trim());
    expect(columns.length).toBe(2);
    expect(columns[0]).toBe('Procurar guildas');
    expect(columns[1]).toContain('Criar guilda');
    expect(getComputedStyle(grid).display).toBe('grid');
    expect(getComputedStyle(grid).gridTemplateColumns).toBe('repeat(2, minmax(0, 1fr))');
    expect(el.querySelector('.block--invites')).toBeNull();
  });

  it('without a guild: received invites come above the two columns', async () => {
    const fixture = TestBed.createComponent(Guilda);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(withGuild(null));
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/guilds/invites')).flush([
      { id: 'i1', guildId: 'g1', name: 'OPV', tag: 'OPV', emblemIcon: 'shield', emblemColor: 'azul', members: 6, maxMembers: 20, fromName: 'Luna', createdAt: '2026-12-22T00:00:00Z' }
    ]);
    http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'GET').flush([]);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const invites = el.querySelector('.block--invites')!;
    expect(invites.textContent).toContain('Convites recebidos · 1');
    expect(invites.compareDocumentPosition(el.querySelector('.none__grid')!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('without a guild: says when the name or the tag is taken', async () => {
    vi.useFakeTimers();
    try {
      const fixture = TestBed.createComponent(Guilda);
      fixture.detectChanges();
      http.expectOne(r => r.url.endsWith('/guilds/mine')).flush(withGuild(null));
      fixture.detectChanges();
      http.expectOne(r => r.url.endsWith('/guilds/invites')).flush([]);
      http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'GET').flush([]);
      const none = fixture.debugElement.query(d => d.name === 'app-guild-none').componentInstance;
      none.setName('Os Devs');
      none.setTag('DEV');
      vi.advanceTimersByTime(400);
      http.expectOne(r => r.url.includes('/guilds/availability')).flush({ nameTaken: true, tagTaken: false });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('.field__error')!.textContent).toBe('Nome já usado');
      expect((el.querySelector('.create__submit') as HTMLButtonElement).disabled).toBe(true);
    } finally {
      vi.useRealTimers();
    }
  });

  it('without a guild: the search lists the guilds with "Entrar", and entering opens the guild (no invite needed)', async () => {
    const { fixture, el } = await open(withGuild(null));
    const none = fixture.debugElement.query(d => d.name === 'app-guild-none').componentInstance;
    none.search();
    http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'GET').flush([
      { id: 'g1', name: 'Os Devs', tag: 'DEV', description: null, members: 3, maxMembers: 20, emblemIcon: 'shield', emblemColor: 'azul', averageLeague: 'Rubi' },
      { id: 'g2', name: 'Lotada', tag: 'FULL', description: null, members: 20, maxMembers: 20, emblemIcon: 'shield', emblemColor: 'azul', averageLeague: null }
    ]);
    fixture.detectChanges();

    const buttons = Array.from(el.querySelectorAll<HTMLButtonElement>('.card__join'));
    expect(buttons.map(b => [b.textContent!.trim(), b.disabled])).toEqual([['Entrar', false], ['Cheia', true]]);

    buttons[0].click();
    const join = http.expectOne(r => r.url.endsWith('/guilds/g1/join') && r.method === 'POST');
    join.flush(withGuild(detail()));
    http.expectOne(r => r.url.endsWith('/guilds/chat')).flush([]);
    fixture.detectChanges();
    expect(el.querySelector('app-guild-none')).toBeNull();
  });
});
