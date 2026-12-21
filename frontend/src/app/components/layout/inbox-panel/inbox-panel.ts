import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SocialService } from '../../../services/social';
import { InboxKind, InboxMessageDto } from '../../../core/api/social.models';
import { GuildApi } from '../../../core/api/guild-api';
import { toApiError } from '../../../core/api/api-error';

const KIND_ICON: Record<InboxKind, string> = {
  Welcome: '👑',
  WeekResult: '🏆',
  PetCare: '🐾',
  FriendInvite: '🤝',
  HouseInvite: '🏠',
  MentorReminder: '📜',
  GuildInvite: '🛡️',
  GuildReward: '⚔️',
  TournamentCancelled: '🏟️',
  TournamentPrize: '💎'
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
  private readonly router = inject(Router);
  private readonly guilds = inject(GuildApi);
  readonly guildError = signal<string | null>(null);

  icon(kind: InboxKind): string {
    return KIND_ICON[kind];
  }

  // Convite ainda pendente: a mensagem mostra Aceitar e Recusar.
  pendingInvite(message: InboxMessageDto): boolean {
    return message.kind === 'FriendInvite' && this.social.friends().incoming.some(f => f.friendshipId === message.refId);
  }

  // Convite de visita: abre o mapa direto na casa do anfitrião.
  visit(message: InboxMessageDto): void {
    this.social.markRead(message);
    this.social.close();
    void this.router.navigate(['/mundo'], { queryParams: { visitar: message.refId } });
  }

  // Convite de guilda ainda não respondido (responder marca a mensagem como lida).
  pendingGuildInvite(message: InboxMessageDto): boolean {
    return message.kind === 'GuildInvite' && !message.read && !!message.refId;
  }

  answerGuild(message: InboxMessageDto, accept: boolean): void {
    this.guildError.set(null);
    const request = accept ? this.guilds.acceptInvite(message.refId!) : this.guilds.declineInvite(message.refId!);
    request.subscribe({
      next: () => {
        this.social.markRead(message);
        if (accept) {
          this.social.close();
          void this.router.navigateByUrl('/guilda');
        }
      },
      error: err => this.guildError.set(toApiError(err).message)
    });
  }

  invite(): void {
    const name = this.userName().trim();
    if (name) {
      this.social.invite(name, () => this.userName.set(''));
    }
  }
}
