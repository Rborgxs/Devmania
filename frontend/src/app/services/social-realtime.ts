import { Injectable, PLATFORM_ID, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { FriendsApi } from '../core/api/friends-api';
import { GuildApi } from '../core/api/guild-api';
import { toApiError } from '../core/api/api-error';
import { GameMode } from '../core/api/duel.models';
import { FriendDuelChallengeDto, FriendDuelDeclinedDto, FriendDuelStartedDto } from '../core/api/social.models';
import { HUBS, REALTIME_CHANNEL_FACTORY, RealtimeChannel } from '../core/realtime/realtime-channel';

export type ChallengeKind = 'friend' | 'guild';

const isGuild = (challenge: FriendDuelChallengeDto) => challenge.kind === 'Guild';

export type OutgoingState = 'waiting' | 'declined' | 'expired' | 'started';

export interface OutgoingChallenge {
  challenge: FriendDuelChallengeDto;
  state: OutgoingState;
}

// Conexão leve aberta enquanto há sessão: conta como "online" para os amigos e entrega os desafios amistosos
// de amigos e de membros da guilda (recebidos e a resposta dos enviados) em qualquer tela.
@Injectable({ providedIn: 'root' })
export class SocialRealtime {
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly api = inject(FriendsApi);
  private readonly guildApi = inject(GuildApi);
  private readonly router = inject(Router);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private channel: RealtimeChannel | null = null;
  private userId: string | null = null;

  readonly incoming = signal<FriendDuelChallengeDto[]>([]);
  readonly outgoing = signal<OutgoingChallenge | null>(null);
  readonly error = signal<string | null>(null);

  connect(userId: string): void {
    if (!this.browser || this.userId === userId) return;
    this.disconnect();
    this.userId = userId;
    const channel = this.createChannel(HUBS.guild);
    this.channel = channel;

    channel.on<FriendDuelChallengeDto>('DuelChallenged', challenge => {
      if (challenge.toUserId !== this.userId) return;
      this.incoming.update(list => [...list.filter(c => c.fromUserId !== challenge.fromUserId), challenge]);
    });
    channel.on<FriendDuelStartedDto>('DuelStarted', started => {
      const out = this.outgoing();
      if (!out || out.challenge.id !== started.challengeId) return;
      this.outgoing.set({ ...out, state: 'started' });
      void this.router.navigate(['/duelo', started.matchId]);
    });
    channel.on<FriendDuelDeclinedDto>('DuelDeclined', declined => {
      this.incoming.update(list => list.filter(c => c.id !== declined.challengeId));
      const out = this.outgoing();
      if (out?.challenge.id === declined.challengeId && out.state === 'waiting') this.outgoing.set({ ...out, state: 'declined' });
    });
    void channel.start().catch(() => undefined);
  }

  disconnect(): void {
    const channel = this.channel;
    this.channel = null;
    this.userId = null;
    this.incoming.set([]);
    this.outgoing.set(null);
    if (channel) void channel.stop().catch(() => undefined);
  }

  // ---------- Enviados ----------

  send(userId: string, mode: GameMode, kind: ChallengeKind = 'friend'): Promise<FriendDuelChallengeDto> {
    this.error.set(null);
    const request = kind === 'guild' ? this.guildApi.challenge(userId, mode) : this.api.challenge(userId, mode);
    return new Promise((resolve, reject) => {
      request.subscribe({
        next: challenge => {
          this.outgoing.set({ challenge, state: 'waiting' });
          resolve(challenge);
        },
        error: err => {
          this.error.set(toApiError(err).message);
          reject(err);
        }
      });
    });
  }

  cancelOutgoing(): void {
    const out = this.outgoing();
    this.outgoing.set(null);
    if (out?.state === 'waiting') this.declineRequest(out.challenge).subscribe({ error: () => undefined });
  }

  markExpired(): void {
    const out = this.outgoing();
    if (out?.state === 'waiting') this.outgoing.set({ ...out, state: 'expired' });
  }

  clearOutgoing(): void {
    this.outgoing.set(null);
  }

  // ---------- Recebidos ----------

  accept(challenge: FriendDuelChallengeDto): void {
    this.error.set(null);
    const request = isGuild(challenge) ? this.guildApi.acceptDuel(challenge.id) : this.api.acceptDuel(challenge.id);
    request.subscribe({
      next: started => {
        this.dismiss(challenge.id);
        void this.router.navigate(['/duelo', started.matchId]);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.dismiss(challenge.id);
      }
    });
  }

  decline(challenge: FriendDuelChallengeDto): void {
    this.dismiss(challenge.id);
    this.declineRequest(challenge).subscribe({ error: () => undefined });
  }

  private declineRequest(challenge: FriendDuelChallengeDto) {
    return isGuild(challenge) ? this.guildApi.declineDuel(challenge.id) : this.api.declineDuel(challenge.id);
  }

  dismiss(challengeId: string): void {
    this.incoming.update(list => list.filter(c => c.id !== challengeId));
  }
}
