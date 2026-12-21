import { Component, DestroyRef, OnInit, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { GuildApi } from '../../../../core/api/guild-api';
import { GUILD_ROLE_LABEL, GuildDuelChallenge, GuildMember, GuildRole, GuildSummary, MyGuild } from '../../../../core/api/guild.models';
import { GameMode } from '../../../../core/api/duel.models';
import { ChatLine } from '../../../../core/api/world.models';
import { toApiError } from '../../../../core/api/api-error';
import { GuildClient } from '../../../../core/realtime/guild-client';
import { HUBS, REALTIME_CHANNEL_FACTORY, hubErrorMessage } from '../../../../core/realtime/realtime-channel';
import { AuthService } from '../../../../services/auth';
import { WalletService } from '../../../../services/wallet';
import { ChatLog } from '../../../../shared/chat-log/chat-log';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';

type GuildTab = 'chat' | 'membros' | 'desafio' | 'evento' | 'duelos';

@Component({
  selector: 'app-guilda',
  standalone: true,
  imports: [ChatLog, SheetPreview],
  host: { id: 'guilda' },
  templateUrl: './guilda.html',
  styleUrl: './guilda.css'
})
export class Guilda implements OnInit {
  private readonly api = inject(GuildApi);
  private readonly auth = inject(AuthService);
  private readonly wallet = inject(WalletService);
  private readonly router = inject(Router);
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private client: GuildClient | null = null;

  readonly mine = signal<MyGuild | null>(null);
  readonly guild = computed(() => this.mine()?.guild ?? null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal(false);
  readonly tab = signal<GuildTab>('chat');
  readonly chat = signal<ChatLine[]>([]);
  readonly results = signal<GuildSummary[]>([]);

  readonly name = signal('');
  readonly tag = signal('');
  readonly description = signal('');
  readonly query = signal('');
  readonly inviteName = signal('');
  readonly duelMode = signal<GameMode>('Fit');

  readonly roleLabel = GUILD_ROLE_LABEL;
  readonly tabs: { id: GuildTab; label: string }[] = [
    { id: 'chat', label: 'Chat do clã' },
    { id: 'membros', label: 'Membros' },
    { id: 'desafio', label: 'Desafio do clã' },
    { id: 'evento', label: 'Chefe da semana' },
    { id: 'duelos', label: 'Duelos' }
  ];

  readonly myId = computed(() => this.auth.player()?.userId ?? null);
  readonly myRole = computed<GuildRole | null>(() => this.guild()?.myRole ?? null);
  readonly canInvite = computed(() => this.myRole() === 'Leader' || this.myRole() === 'Officer');
  readonly challengePercent = computed(() => {
    const c = this.guild()?.challenge;
    return c ? Math.min(100, Math.round((c.done / Math.max(1, c.goal)) * 100)) : 0;
  });
  readonly bossPercent = computed(() => {
    const e = this.guild()?.event;
    return e ? Math.max(0, Math.round(((e.hp - e.damage) / Math.max(1, e.hp)) * 100)) : 0;
  });
  readonly incomingDuels = computed(() => (this.guild()?.duels ?? []).filter(d => d.toUserId === this.myId()));
  readonly outgoingDuels = computed(() => (this.guild()?.duels ?? []).filter(d => d.fromUserId === this.myId()));

  ngOnInit(): void {
    this.load();
    this.search();
    if (this.isBrowser) {
      void this.connect();
    }
  }

  load(): void {
    this.api.mine().subscribe({
      next: mine => {
        const joined = !this.mine()?.guild && !!mine.guild;
        this.mine.set(mine);
        this.loading.set(false);
        if (mine.guild) this.loadChat();
        if (joined) void this.client?.rejoin().catch(() => undefined);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  search(): void {
    this.api.search(this.query().trim()).subscribe({ next: list => this.results.set(list), error: () => this.results.set([]) });
  }

  create(): void {
    const cost = this.mine()?.creationCost ?? 0;
    this.run(this.api.create(this.name(), this.tag(), this.description()), mine => {
      this.mine.set(mine);
      this.wallet.setBalance(this.wallet.coins() - cost);
      this.flash('Guilda criada! Convide seus amigos.');
      this.loadChat();
      void this.client?.rejoin().catch(() => undefined);
    });
  }

  invite(): void {
    const name = this.inviteName().trim();
    if (!name) return;
    this.run(this.api.invite(name), () => {
      this.inviteName.set('');
      this.flash(`Convite enviado para ${name}.`);
    });
  }

  setRole(member: GuildMember, role: GuildRole): void {
    this.run(this.api.setRole(member.userId, role), mine => this.mine.set(mine));
  }

  kick(member: GuildMember): void {
    this.run(this.api.kick(member.userId), mine => this.mine.set(mine));
  }

  leave(): void {
    this.run(this.api.leave(), () => {
      this.mine.update(m => (m ? { ...m, guild: null } : m));
      this.chat.set([]);
      this.flash('Você saiu da guilda.');
      this.search();
    });
  }

  challenge(member: GuildMember): void {
    this.run(this.api.challenge(member.userId, this.duelMode()), () => {
      this.flash(`Desafio enviado para ${member.displayName}. Vale 2 minutos.`);
      this.tab.set('duelos');
      this.load();
    });
  }

  acceptDuel(duel: GuildDuelChallenge): void {
    this.run(this.api.acceptDuel(duel.id), started => void this.router.navigate(['/duelo', started.matchId]));
  }

  declineDuel(duel: GuildDuelChallenge): void {
    this.run(this.api.declineDuel(duel.id), () => this.load());
  }

  sendChat(text: string): void {
    if (!this.client) {
      this.flash('O chat não está conectado.');
      return;
    }
    this.client.sendChat(text).catch(err => this.flash(hubErrorMessage(err)));
  }

  until(iso: string): string {
    const ms = new Date(iso).getTime() - Date.now();
    if (ms <= 0) return 'terminando';
    const days = Math.floor(ms / 86400000);
    const hours = Math.floor((ms % 86400000) / 3600000);
    return days > 0 ? `${days}d ${hours}h` : `${hours}h`;
  }

  private loadChat(): void {
    this.api.chat().subscribe({ next: lines => this.chat.set(lines), error: () => undefined });
  }

  private async connect(): Promise<void> {
    const client = new GuildClient(this.createChannel(HUBS.guild));
    client.onChat(line => this.chat.update(lines => [...lines, line].slice(-50)));
    client.onChanged(() => this.load());
    client.onDuelChallenged(duel => {
      this.load();
      if (duel.toUserId === this.myId()) this.flash(`${duel.fromName} desafiou você para um duelo de ${duel.mode}!`);
    });
    client.onDuelStarted(started => void this.router.navigate(['/duelo', started.matchId]));
    this.destroyRef.onDestroy(() => void client.stop().catch(() => undefined));
    try {
      await client.start();
      this.client = client;
    } catch {
      this.flash('Não foi possível conectar ao chat do clã agora.');
    }
  }

  private run<T>(request: Observable<T>, done: (value: T) => void): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    request.subscribe({
      next: value => {
        this.busy.set(false);
        done(value);
      },
      error: err => {
        this.busy.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }

  private flash(text: string): void {
    this.notice.set(text);
    setTimeout(() => this.notice.set(null), 4000);
  }
}
