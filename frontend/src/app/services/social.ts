import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { InboxApi } from '../core/api/inbox-api';
import { FriendsApi } from '../core/api/friends-api';
import { toApiError } from '../core/api/api-error';
import { FriendsDto, InboxDto, InboxMessageDto } from '../core/api/social.models';
import { AuthService } from './auth';

export type InboxTab = 'mensagens' | 'amigos';

const NO_FRIENDS: FriendsDto = { friends: [], incoming: [], outgoing: [] };

// Inbox e amigos: o painel abre pelo cabeçalho ou pelo HUD do mapa.
@Injectable({ providedIn: 'root' })
export class SocialService {
  private readonly inboxApi = inject(InboxApi);
  private readonly friendsApi = inject(FriendsApi);
  private readonly auth = inject(AuthService);

  readonly open = signal(false);
  readonly tab = signal<InboxTab>('mensagens');
  readonly messages = signal<InboxMessageDto[]>([]);
  readonly friends = signal<FriendsDto>(NO_FRIENDS);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  private readonly loadedUnread = signal<number | null>(null);

  // Antes de abrir o painel, o contador vem do /players/me.
  readonly unread = computed(() => this.loadedUnread() ?? this.auth.player()?.unreadInbox ?? 0);
  readonly streak = computed(() => this.auth.player()?.streak?.current ?? 0);

  show(tab: InboxTab = 'mensagens'): void {
    this.tab.set(tab);
    this.open.set(true);
    this.refresh();
  }

  close(): void {
    this.open.set(false);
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

  remove(friendshipId: string): void {
    this.run(this.friendsApi.remove(friendshipId), friends => this.setFriends(friends));
  }

  // Responder um convite também marca a mensagem dele como lida.
  private afterAnswer(friends: FriendsDto): void {
    this.setFriends(friends);
    this.inboxApi.list().subscribe({ next: inbox => this.setInbox(inbox), error: e => this.fail(e) });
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
