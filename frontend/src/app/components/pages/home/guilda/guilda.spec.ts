import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { Guilda } from './guilda';
import { AuthService } from '../../../../services/auth';
import { WalletService } from '../../../../services/wallet';
import { PlayerMe } from '../../../../core/api/api.models';
import { GuildDetail, GuildDuelChallenge, MyGuild } from '../../../../core/api/guild.models';
import { REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../../../../testing/fake-realtime-channel';

const ME = 'u1';
const future = new Date(Date.now() + 3 * 86400000).toISOString();

function detail(overrides: Partial<GuildDetail> = {}): GuildDetail {
  return {
    id: 'g1',
    name: 'Os Devs',
    tag: 'DEV',
    description: null,
    ownerId: ME,
    createdAt: '2026-12-20T00:00:00Z',
    myRole: 'Leader',
    maxMembers: 20,
    members: [
      { userId: ME, displayName: 'Arthur', avatarUrl: null, role: 'Leader', joinedAt: '2026-12-20T00:00:00Z', weekContributions: 4 },
      { userId: 'u2', displayName: 'Morgana', avatarUrl: null, role: 'Member', joinedAt: '2026-12-20T00:00:00Z', weekContributions: 1 }
    ],
    challenge: { startsAt: '2026-12-20T03:00:00Z', endsAt: future, goal: 10, done: 5, mine: 4, reward: 30 },
    event: {
      id: 1, name: 'O Fantasma do Null', enemy: 'fantasma', description: 'Boo.', hp: 600, damage: 150, myDamage: 100,
      startsAt: '2026-12-20T03:00:00Z', endsAt: future, defeated: false, reward: 50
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
    http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'GET').flush([]);
    if (mine.guild) {
      http.expectOne(r => r.url.endsWith('/guilds/chat')).flush([]);
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('without a guild, creates one and pays the cost', async () => {
    const fixture = await open(withGuild(null));
    const guild = fixture.componentInstance;
    const wallet = TestBed.inject(WalletService);
    wallet.setBalance(150);

    guild.name.set('Os Devs');
    guild.tag.set('DEV');
    guild.create();
    const request = http.expectOne(r => r.url.endsWith('/guilds') && r.method === 'POST');
    expect(request.request.body).toEqual({ name: 'Os Devs', tag: 'DEV', description: '' });
    request.flush(withGuild(detail()));
    http.expectOne(r => r.url.endsWith('/guilds/chat')).flush([]);

    expect(guild.guild()?.tag).toBe('DEV');
    expect(wallet.coins()).toBe(50);
    expect(channel.calls('Rejoin').length).toBe(1);
  });

  it('shows the clan goal and the boss life left', async () => {
    const guild = (await open(withGuild(detail()))).componentInstance;
    expect(guild.challengePercent()).toBe(50);
    expect(guild.bossPercent()).toBe(75);
  });

  it('only the leader and officers invite', async () => {
    const leader = (await open(withGuild(detail()))).componentInstance;
    expect(leader.canInvite()).toBe(true);

    leader.inviteName.set(' morgana ');
    leader.invite();
    const request = http.expectOne(r => r.url.endsWith('/guilds/invites'));
    expect(request.request.body).toEqual({ userName: 'morgana' });
    request.flush(null);
    expect(leader.notice()).toBe('Convite enviado para morgana.');
  });

  it('a member cannot invite', async () => {
    const member = (await open(withGuild(detail({ myRole: 'Member' })))).componentInstance;
    expect(member.canInvite()).toBe(false);
  });

  it('receives the clan chat through the hub and sends through it', async () => {
    const guild = (await open(withGuild(detail()))).componentInstance;
    expect(channel.started).toBe(true);

    channel.emit('ChatMessage', { id: 1, channel: 'guild:g1', userId: 'u2', displayName: 'Morgana', text: 'oi', createdAt: '' });
    expect(guild.chat().map(l => l.text)).toEqual(['oi']);

    guild.sendChat('olá, clã');
    expect(channel.calls('SendChat')[0].args).toEqual(['olá, clã']);
  });

  it('splits incoming and outgoing duel challenges, and accepting enters the duel', async () => {
    const incoming: GuildDuelChallenge = { id: 'd1', fromUserId: 'u2', fromName: 'Morgana', toUserId: ME, toName: 'Arthur', mode: 'Fit', expiresAt: future };
    const outgoing: GuildDuelChallenge = { ...incoming, id: 'd2', fromUserId: ME, toUserId: 'u2' };
    const guild = (await open(withGuild(detail({ duels: [incoming, outgoing] })))).componentInstance;
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    expect(guild.incomingDuels().map(d => d.id)).toEqual(['d1']);
    expect(guild.outgoingDuels().map(d => d.id)).toEqual(['d2']);

    guild.acceptDuel(incoming);
    http.expectOne(r => r.url.endsWith('/guilds/duels/d1/accept')).flush({ challengeId: 'd1', matchId: 'm9' });
    expect(navigate).toHaveBeenCalledWith(['/duelo', 'm9']);
  });

  it('a duel started by the opponent opens the duel too', async () => {
    await open(withGuild(detail()));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    channel.emit('DuelStarted', { challengeId: 'd1', matchId: 'm10' });
    expect(navigate).toHaveBeenCalledWith(['/duelo', 'm10']);
  });
});
