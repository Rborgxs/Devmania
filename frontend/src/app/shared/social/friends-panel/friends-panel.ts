import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { HouseApi } from '../../../core/api/house-api';
import { toApiError } from '../../../core/api/api-error';
import { FriendDto } from '../../../core/api/social.models';
import { SocialService } from '../../../services/social';
import { PxIcon } from '../../px-icon/px-icon';
import { SheetPreview } from '../../sheet-preview/sheet-preview';
import { FriendProfileDialog } from '../friend-profile-dialog/friend-profile-dialog';
import { ChallengeDialog, ChallengeTarget } from '../challenge-dialog/challenge-dialog';
import { friendLeague, presenceOf, whereLabel } from '../social-format';

// Amigos: compacta na coluna da Arena; larga (duas colunas) no pop-up da casa. Convidar, convites, busca, lista com status e ações.
@Component({
  selector: 'app-friends-panel',
  standalone: true,
  imports: [PxIcon, SheetPreview, FriendProfileDialog, ChallengeDialog],
  templateUrl: './friends-panel.html',
  styleUrl: './friends-panel.css'
})
export class FriendsPanel implements OnInit {
  readonly social = inject(SocialService);
  readonly variant = input<'compact' | 'wide'>('compact');
  // Amigos que já estão nesta casa: sem o botão "convidar pra casa".
  readonly inviteHidden = input<readonly string[]>([]);
  private readonly house = inject(HouseApi);

  readonly userName = signal('');
  readonly query = signal('');
  readonly incomingOpen = signal(true);
  readonly feedback = signal<{ tone: 'ok' | 'error'; text: string } | null>(null);
  readonly profileOf = signal<FriendDto | null>(null);
  readonly challengeOf = signal<ChallengeTarget | null>(null);
  readonly hasDialog = computed(() => this.profileOf() !== null || this.challengeOf() !== null);

  readonly presenceOf = presenceOf;
  readonly whereLabel = whereLabel;
  readonly friendLeague = friendLeague;

  readonly friends = computed(() => {
    const q = this.query().trim().toLowerCase();
    return this.social.friends().friends.filter(f => !q || f.displayName.toLowerCase().includes(q));
  });

  ngOnInit(): void {
    this.social.loadFriends();
  }

  invite(event: Event): void {
    event.preventDefault();
    const name = this.userName().trim().replace(/^@/, '');
    if (!name) return;
    this.feedback.set(null);
    this.social.invite(name, () => {
      this.feedback.set({ tone: 'ok', text: `Convite enviado para @${name}` });
      this.userName.set('');
    });
  }

  canChallenge(friend: FriendDto): boolean {
    return presenceOf(friend) === 'Online';
  }

  canInvite(friend: FriendDto): boolean {
    return presenceOf(friend) !== 'Offline';
  }

  openChallenge(friend: FriendDto): void {
    this.challengeOf.set({ userId: friend.userId, displayName: friend.displayName, league: friend.league ?? null });
  }

  fromProfile(target: ChallengeTarget): void {
    this.profileOf.set(null);
    this.challengeOf.set(target);
  }

  inviteHome(friendUserId: string, name: string): void {
    this.feedback.set(null);
    this.house.invite(friendUserId).subscribe({
      next: () => this.feedback.set({ tone: 'ok', text: `${name} foi convidado para a sua casa` }),
      error: err => this.feedback.set({ tone: 'error', text: toApiError(err).message })
    });
  }

  removeFriend(friend: FriendDto): void {
    this.profileOf.set(null);
    this.social.remove(friend.friendshipId);
  }
}
