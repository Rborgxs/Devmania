import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SocialService } from '../../../services/social';
import { InboxKind, InboxMessageDto } from '../../../core/api/social.models';

const KIND_ICON: Record<InboxKind, string> = {
  Welcome: '👑',
  WeekResult: '🏆',
  PetCare: '🐾',
  FriendInvite: '🤝'
};

@Component({
  selector: 'app-inbox-panel',
  standalone: true,
  imports: [DatePipe, FormsModule],
  templateUrl: './inbox-panel.html',
  styleUrl: './inbox-panel.css'
})
export class InboxPanel {
  readonly social = inject(SocialService);
  readonly userName = signal('');

  icon(kind: InboxKind): string {
    return KIND_ICON[kind];
  }

  // Convite ainda pendente: a mensagem mostra Aceitar e Recusar.
  pendingInvite(message: InboxMessageDto): boolean {
    return message.kind === 'FriendInvite' && this.social.friends().incoming.some(f => f.friendshipId === message.refId);
  }

  invite(): void {
    const name = this.userName().trim();
    if (name) {
      this.social.invite(name, () => this.userName.set(''));
    }
  }
}
