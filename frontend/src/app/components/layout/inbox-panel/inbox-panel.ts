import { Component, ElementRef, PLATFORM_ID, afterRenderEffect, computed, inject, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { SocialService } from '../../../services/social';
import { AuthService } from '../../../services/auth';
import { InboxFilter, InboxKind, InboxMessageDto } from '../../../core/api/social.models';
import { PxIcon } from '../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../shared/sheet-preview/sheet-preview';
import { masterProfileSrc } from '../../pages/home/duel/duel-format';
import { FriendInviteState, friendInviteState, groupByDay, isPendingInvite, matchesFilter, pendingInvites, timeLabel } from './inbox-format';

// O que o refId guarda: FriendInvite = id da amizade (POST /friends/{id}/accept|decline);
// HouseInvite = id do anfitrião (/mundo?visitar=<id>); GuildInvite = id do convite (POST /guilds/invites/{id}/accept|decline).
// Os demais tipos não usam refId; o PetCare traz o pet em petAsset.

type IconKind = 'icon' | 'master' | 'pet';

interface MessageLook {
  tone: string;
  kind: IconKind;
  icon: string;
}

const LOOK: Record<InboxKind, MessageLook> = {
  HouseInvite: { tone: 'blue', kind: 'icon', icon: 'home' },
  FriendInvite: { tone: 'brown', kind: 'icon', icon: 'user' },
  GuildInvite: { tone: 'purple', kind: 'icon', icon: 'shield' },
  TournamentPrize: { tone: 'purple', kind: 'icon', icon: 'trophy' },
  GuildReward: { tone: 'gold', kind: 'icon', icon: 'shield' },
  PetCare: { tone: 'red', kind: 'pet', icon: 'heart' },
  WeekResult: { tone: 'neutral', kind: 'icon', icon: 'flag' },
  MentorReminder: { tone: 'master', kind: 'master', icon: 'chat' },
  Welcome: { tone: 'master', kind: 'master', icon: 'chat' },
  TournamentCancelled: { tone: 'gray', kind: 'icon', icon: 'trophy' }
};

export const FILTERS: { key: InboxFilter; label: string }[] = [
  { key: 'todas', label: 'Todas' },
  { key: 'convites', label: 'Convites' },
  { key: 'recompensas', label: 'Recompensas' },
  { key: 'avisos', label: 'Avisos' }
];

// Painel do inbox, ancorado no botão do topo.
@Component({
  selector: 'app-inbox-panel',
  standalone: true,
  imports: [PxIcon, SheetPreview],
  host: { '(document:keydown.escape)': 'onEscape()' },
  templateUrl: './inbox-panel.html',
  styleUrl: './inbox-panel.css'
})
export class InboxPanel {
  readonly social = inject(SocialService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly filters = FILTERS;
  readonly now = signal(new Date());
  readonly masterImage = computed(() => masterProfileSrc(this.auth.player()?.master?.imageUrl));
  readonly masterName = computed(() => this.auth.player()?.master?.name ?? 'O mestre');

  readonly groups = computed(() => {
    const filter = this.social.filter();
    return groupByDay(this.social.messages().filter(m => matchesFilter(m.kind, filter)), this.now());
  });
  readonly pendingCount = computed(() => pendingInvites(this.social.messages(), this.social.friends()));

  private readonly title = viewChild<ElementRef<HTMLElement>>('title');

  constructor() {
    // Ao abrir: o foco vai para o título e o "agora" dos horários é atualizado.
    let wasOpen = false;
    afterRenderEffect(() => {
      const open = this.social.open();
      const title = this.title();
      if (open && !wasOpen && title && this.browser) {
        this.now.set(new Date());
        title.nativeElement.focus();
      }
      wasOpen = open && !!title;
    });
  }

  look(kind: InboxKind): MessageLook {
    return LOOK[kind];
  }

  tone(message: InboxMessageDto): string {
    if (message.kind !== 'WeekResult') return LOOK[message.kind].tone;
    return message.weekOutcome === 'Promoted' ? 'green' : message.weekOutcome === 'Relegated' ? 'red' : 'neutral';
  }

  weekIcon(message: InboxMessageDto): string {
    return message.weekOutcome === 'Promoted' ? 'arrow-up' : message.weekOutcome === 'Relegated' ? 'arrow-down' : 'flag';
  }

  time(message: InboxMessageDto): string {
    return timeLabel(message.createdAt, this.now());
  }

  friendState(message: InboxMessageDto): FriendInviteState {
    return friendInviteState(message, this.social.friends());
  }

  pending(message: InboxMessageDto): boolean {
    return isPendingInvite(message, this.social.friends());
  }

  onEscape(): void {
    if (this.social.open()) this.social.close();
  }

  read(message: InboxMessageDto): void {
    this.social.markRead(message);
  }

  visit(message: InboxMessageDto): void {
    this.social.markRead(message);
    this.social.close();
    void this.router.navigate(['/mundo'], { queryParams: { visitar: message.refId } });
  }

  goToVet(message: InboxMessageDto): void {
    this.social.markRead(message);
    this.social.close();
    void this.router.navigate(['/mundo'], { queryParams: { predio: 'pets' } });
  }
}
