import { Component, DestroyRef, OnInit, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { GuildApi } from '../../../../core/api/guild-api';
import { GUILD_ROLE_LABEL, GuildMember, MyGuild } from '../../../../core/api/guild.models';
import { ChatLine } from '../../../../core/api/world.models';
import { toApiError } from '../../../../core/api/api-error';
import { GuildClient } from '../../../../core/realtime/guild-client';
import { HUBS, REALTIME_CHANNEL_FACTORY, hubErrorMessage } from '../../../../core/realtime/realtime-channel';
import { AuthService } from '../../../../services/auth';
import { leagueLabel } from '../../../../shared/league-label';
import { PxDialog } from '../../../../shared/px-dialog/px-dialog';
import { ChallengeDialog, ChallengeTarget } from '../../../../shared/social/challenge-dialog/challenge-dialog';
import { FriendProfileDialog } from '../../../../shared/social/friend-profile-dialog/friend-profile-dialog';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';
import { CHAT_HISTORY, TavernChat, TavernFeedItem } from '../mundo/panels/tavern-chat/tavern-chat';
import { GuildEmblem } from './emblem/emblem';
import { GuildEventTab } from './event-tab/event-tab';
import { GuildHall } from './hall/hall';
import { GuildMembersTab } from './members-tab/members-tab';
import { NoGuild } from './no-guild/no-guild';
import { LoadingScreen } from '../../../../shared/loading-screen/loading-screen';

export type GuildTab = 'chat' | 'evento' | 'membros';

const ROLE_COLOR = { Leader: '#f3d27a', Officer: '#7fa7e8' } as const;
const RELOAD_DEBOUNCE_MS = 1000;

@Component({
  selector: 'app-guilda',
  standalone: true,
  imports: [LoadingScreen, TavernChat, GuildEmblem, GuildEventTab, GuildHall, GuildMembersTab, NoGuild, FriendProfileDialog, ChallengeDialog, PxDialog, SheetPreview],
  host: { id: 'guilda' },
  templateUrl: './guilda.html',
  styleUrl: './guilda.css'
})
export class Guilda implements OnInit {
  private readonly api = inject(GuildApi);
  private readonly auth = inject(AuthService);
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private client: GuildClient | null = null;
  private reloadTimer: ReturnType<typeof setTimeout> | null = null;

  readonly mine = signal<MyGuild | null>(null);
  readonly guild = computed(() => this.mine()?.guild ?? null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly chatError = signal<string | null>(null);
  readonly tab = signal<GuildTab>('chat');
  readonly chat = signal<ChatLine[]>([]);
  readonly profileOf = signal<GuildMember | null>(null);
  readonly challengeOf = signal<ChallengeTarget | null>(null);

  readonly tabs: { id: GuildTab; label: string }[] = [
    { id: 'chat', label: 'Chat' },
    { id: 'evento', label: 'Evento' },
    { id: 'membros', label: 'Membros' }
  ];
  readonly roleLabel = GUILD_ROLE_LABEL;

  readonly myId = computed(() => this.auth.player()?.userId ?? null);
  readonly feed = computed<TavernFeedItem[]>(() => this.chat().map(line => ({ kind: 'line', id: `l${line.id}`, line })));
  readonly skins = computed(() => new Map((this.guild()?.members ?? []).filter(m => m.skin).map(m => [m.userId, m.skin!])));
  readonly nameColors = computed(() => new Map((this.guild()?.members ?? [])
    .filter(m => m.role !== 'Member').map(m => [m.userId, ROLE_COLOR[m.role as 'Leader' | 'Officer']])));
  readonly badges = computed(() => new Map((this.guild()?.members ?? [])
    .filter(m => m.role !== 'Member').map(m => [m.userId, GUILD_ROLE_LABEL[m.role]])));

  ngOnInit(): void {
    this.load();
    if (this.isBrowser) void this.connect();
    this.destroyRef.onDestroy(() => {
      if (this.reloadTimer) clearTimeout(this.reloadTimer);
    });
  }

  load(): void {
    this.api.mine().subscribe({
      next: mine => this.apply(mine),
      error: err => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  apply(mine: MyGuild): void {
    const joined = !this.mine()?.guild && !!mine.guild;
    this.mine.set(mine);
    this.loading.set(false);
    if (joined) {
      this.loadChat();
      void this.client?.rejoin().catch(() => undefined);
    }
  }

  selectTab(tab: GuildTab): void {
    this.tab.set(tab);
    if (tab === 'evento') this.load();
  }

  onTabKey(event: KeyboardEvent): void {
    if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft') return;
    event.preventDefault();
    const index = this.tabs.findIndex(t => t.id === this.tab());
    const next = this.tabs[(index + (event.key === 'ArrowRight' ? 1 : this.tabs.length - 1)) % this.tabs.length];
    this.selectTab(next.id);
    (event.currentTarget as HTMLElement).querySelector<HTMLElement>(`#guild-tab-${next.id}`)?.focus();
  }

  left(): void {
    this.mine.update(m => (m ? { ...m, guild: null } : m));
    this.chat.set([]);
    this.tab.set('chat');
  }

  sendChat(text: string): void {
    this.chatError.set(null);
    if (!this.client) {
      this.chatError.set('O chat não está conectado.');
      return;
    }
    this.client.sendChat(text).catch(err => this.chatError.set(hubErrorMessage(err)));
  }

  league(member: GuildMember): string {
    return leagueLabel(member.league, member.division);
  }

  challengeFromProfile(target: ChallengeTarget): void {
    this.profileOf.set(null);
    this.challengeOf.set({ ...target, kind: 'guild' });
  }

  private scheduleReload(): void {
    if (this.reloadTimer) clearTimeout(this.reloadTimer);
    this.reloadTimer = setTimeout(() => {
      this.reloadTimer = null;
      this.load();
    }, RELOAD_DEBOUNCE_MS);
  }

  private loadChat(): void {
    this.api.chat().subscribe({ next: lines => this.chat.set(lines.slice(-CHAT_HISTORY)), error: () => undefined });
  }

  private async connect(): Promise<void> {
    const client = new GuildClient(this.createChannel(HUBS.guild));
    client.onChat(line => this.chat.update(lines => [...lines, line].slice(-CHAT_HISTORY)));
    client.onChanged(() => this.scheduleReload());
    client.onPresence(() => this.scheduleReload());
    client.onProgress(() => this.scheduleReload());
    this.destroyRef.onDestroy(() => void client.stop().catch(() => undefined));
    try {
      await client.start();
      this.client = client;
    } catch {
      this.chatError.set('Não foi possível conectar ao chat do clã agora.');
    }
  }
}
