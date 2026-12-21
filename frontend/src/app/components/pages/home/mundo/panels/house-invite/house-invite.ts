import { Component, OnInit, inject, signal } from '@angular/core';
import { FriendsApi } from '../../../../../../core/api/friends-api';
import { HouseApi } from '../../../../../../core/api/house-api';
import { FriendDto } from '../../../../../../core/api/social.models';
import { toApiError } from '../../../../../../core/api/api-error';

// Convites de visita: cada amigo pode ser chamado para a sua casa.
@Component({
  selector: 'app-house-invite',
  standalone: true,
  template: `
    <div class="invite">
      <p class="invite__hint">Convide um amigo: ele recebe a mensagem no inbox e entra aqui pelo botão Visitar.</p>
      @if (feedback(); as f) {
        <p class="invite__feedback" [class.invite__feedback--error]="!f.ok" role="status">{{ f.text }}</p>
      }
      @for (friend of friends(); track friend.friendshipId) {
        <div class="invite__friend">
          <span class="invite__name">{{ friend.displayName }}</span>
          <button type="button" class="invite__button" [disabled]="sent().has(friend.userId) || busy() === friend.userId" (click)="send(friend)">
            {{ sent().has(friend.userId) ? 'Convidado' : 'Convidar' }}
          </button>
        </div>
      } @empty {
        <p class="invite__hint">{{ loading() ? 'Carregando seus amigos…' : 'Você ainda não tem amigos. Convide alguém pelo Inbox.' }}</p>
      }
    </div>
  `,
  styles: `
    .invite { display: flex; flex-direction: column; gap: 0.5rem; }
    .invite__hint { margin: 0; font-family: var(--fonte-std); color: var(--color-gray); font-size: 0.85rem; }
    .invite__feedback { margin: 0; font-family: var(--fonte-std); color: var(--color-success); font-size: 0.85rem; }
    .invite__feedback--error { color: var(--color-danger); }
    .invite__friend { display: flex; align-items: center; gap: 0.75rem; padding: 0.6rem 0.75rem; background: var(--color-black); border-radius: 6px; }
    .invite__name { flex: 1; font-family: var(--fonte-std); color: var(--color-yellow-secundary); }
    .invite__button {
      padding: 0.35rem 0.9rem; border: 1px solid var(--color-yellow-primary); border-radius: 6px;
      background: var(--color-yellow-primary); color: var(--color-black); font-family: var(--fonte-std); cursor: pointer;
    }
    .invite__button:disabled { opacity: 0.5; cursor: default; }
  `
})
export class HouseInvite implements OnInit {
  private readonly friendsApi = inject(FriendsApi);
  private readonly houseApi = inject(HouseApi);

  readonly friends = signal<FriendDto[]>([]);
  readonly loading = signal(true);
  readonly busy = signal<string | null>(null);
  readonly sent = signal(new Set<string>());
  readonly feedback = signal<{ ok: boolean; text: string } | null>(null);

  ngOnInit(): void {
    this.friendsApi.list().subscribe({
      next: list => {
        this.friends.set(list.friends);
        this.loading.set(false);
      },
      error: error => {
        this.loading.set(false);
        this.feedback.set({ ok: false, text: toApiError(error).message });
      }
    });
  }

  send(friend: FriendDto): void {
    this.busy.set(friend.userId);
    this.houseApi.invite(friend.userId).subscribe({
      next: () => {
        this.busy.set(null);
        this.sent.update(set => new Set(set).add(friend.userId));
        this.feedback.set({ ok: true, text: `${friend.displayName} recebeu o convite.` });
      },
      error: error => {
        this.busy.set(null);
        this.feedback.set({ ok: false, text: toApiError(error).message });
      }
    });
  }
}
