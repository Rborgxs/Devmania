import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { InboxApi } from '../core/api/inbox-api';
import { FriendsApi } from '../core/api/friends-api';
import { toApiError } from '../core/api/api-error';
import { GuildApi } from '../core/api/guild-api';
import { FriendsDto, InboxDto, InboxFilter, InboxMessageDto } from '../core/api/social.models';
import { AuthService } from './auth';

const NO_FRIENDS: FriendsDto = { friends: [], incoming: [], outgoing: [] };

// Inbox (painel do topo) e a lista de amigos (painel da Arena).
@Injectable({ providedIn: 'root' })
export class SocialService {
  private readonly inboxApi = inject(InboxApi);
  private readonly friendsApi = inject(FriendsApi);
  private readonly guildApi = inject(GuildApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  // Quem abriu o painel (o botão do topo) recebe o foco de volta ao fechar.
  private opener: HTMLElement | null = null;

  readonly open = signal(false);
  readonly filter = signal<InboxFilter>('todas');
  readonly messages = signal<InboxMessageDto[]>([]);
  readonly friends = signal<FriendsDto>(NO_FRIENDS);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  private readonly loadedUnread = signal<number | null>(null);

  // Antes de abrir o painel, o contador vem do /players/me.
  readonly unread = computed(() => this.loadedUnread() ?? this.auth.player()?.unreadInbox ?? 0);
  readonly streak = computed(() => this.auth.player()?.streak?.current ?? 0);

  show(): void {
    if (this.browser) this.opener = this.document.activeElement as HTMLElement | null;
    this.filter.set('todas');
    this.open.set(true);
    this.refresh();
  }

  toggle(): void {
    if (this.open()) this.close();
    else this.show();
  }

  close(): void {
    if (!this.open()) return;
    this.open.set(false);
    if (this.opener?.isConnected) this.opener.focus();
    this.opener = null;
  }

  refresh(): void {
    this.loading.set(true);
    this.error.set(null);
    this.inboxApi.list().subscribe({ next: inbox => this.setInbox(inbox), error: e => this.fail(e) });
    this.friendsApi.list().subscribe({ next: friends => this.setFriends(friends), error: e => this.fail(e) });
  }

  // Só a lista de amigos (aba Amigos da Arena e da Casa), sem recarregar o inbox.
  loadFriends(): void {
    this.friendsApi.list().subscribe({ next: friends => this.setFriends(friends), error: e => this.fail(e) });
  }

  markRead(message: InboxMessageDto): void {
    if (!message.read) {
      this.run(this.inboxApi.markRead(message.id), inbox => this.setInbox(inbox));
    }
  }

  markAllRead(): void {
    this.run(this.inboxApi.markAllRead(), inbox => this.setInbox(inbox));
  }

  invite(userName: string, done: () => void): void {
    this.run(this.friendsApi.invite(userName), friends => {
      this.setFriends(friends);
      done();
    });
  }

  accept(friendshipId: string): void {
    this.run(this.friendsApi.accept(friendshipId), friends => this.afterAnswer(friends));
  }

  decline(friendshipId: string): void {
    this.run(this.friendsApi.decline(friendshipId), friends => this.afterAnswer(friends));
  }

  // Convite de amizade pelo inbox: responde e marca a mensagem como lida.
  answerFriend(message: InboxMessageDto, accept: boolean): void {
    const request = accept ? this.friendsApi.accept(message.refId!) : this.friendsApi.decline(message.refId!);
    this.run(request, friends => {
      this.setFriends(friends);
      this.markReadOrReload(message);
    });
  }

  // Convite de guilda: aceitar leva à tela da Guilda.
  answerGuild(message: InboxMessageDto, accept: boolean): void {
    const request = accept ? this.guildApi.acceptInvite(message.refId!) : this.guildApi.declineInvite(message.refId!);
    this.run(request, () => {
      this.markReadOrReload(message);
      if (accept) {
        this.close();
        void this.router.navigateByUrl('/guilda');
      }
    });
  }

  remove(friendshipId: string): void {
    this.run(this.friendsApi.remove(friendshipId), friends => this.setFriends(friends));
  }

  // Responder um convite também marca a mensagem dele como lida.
  private afterAnswer(friends: FriendsDto): void {
    this.setFriends(friends);
    this.inboxApi.list().subscribe({ next: inbox => this.setInbox(inbox), error: e => this.fail(e) });
  }

  private markReadOrReload(message: InboxMessageDto): void {
    if (message.read) {
      this.inboxApi.list().subscribe({ next: inbox => this.setInbox(inbox), error: e => this.fail(e) });
    } else {
      this.run(this.inboxApi.markRead(message.id), inbox => this.setInbox(inbox));
    }
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.error.set(null);
    request.subscribe({ next, error: e => this.fail(e) });
  }

  private setInbox(inbox: InboxDto): void {
    this.messages.set(inbox.messages);
    this.loadedUnread.set(inbox.unread);
    this.loading.set(false);
  }

  private setFriends(friends: FriendsDto): void {
    this.friends.set(friends);
  }

  private fail(error: unknown): void {
    this.loading.set(false);
    this.error.set(toApiError(error).message);
  }
}
