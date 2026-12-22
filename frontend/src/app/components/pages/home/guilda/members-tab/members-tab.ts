import { Component, computed, inject, input, output, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { GuildApi } from '../../../../../core/api/guild-api';
import { GUILD_ROLE_LABEL, GuildDetail, GuildMember, GuildRole, MyGuild } from '../../../../../core/api/guild.models';
import { toApiError } from '../../../../../core/api/api-error';
import { leagueLabel } from '../../../../../shared/league-label';
import { PxDialog } from '../../../../../shared/px-dialog/px-dialog';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../../../shared/sheet-preview/sheet-preview';
import { ChallengeDialog, ChallengeTarget } from '../../../../../shared/social/challenge-dialog/challenge-dialog';

export type MemberAction = 'promote' | 'demote' | 'transfer' | 'kick';

interface Confirm {
  member: GuildMember;
  action: 'transfer' | 'kick';
}

const STATUS_LABEL = { Online: 'online', InDuel: 'em duelo', Offline: 'offline' } as const;

// O que cada cargo pode fazer com um membro: o líder tudo (menos consigo), o oficial só expulsar membros.
export function memberActions(myRole: GuildRole, myId: string | null, member: GuildMember): MemberAction[] {
  if (member.userId === myId) return [];
  if (myRole === 'Leader') return [member.role === 'Member' ? 'promote' : 'demote', 'transfer', 'kick'];
  if (myRole === 'Officer' && member.role === 'Member') return ['kick'];
  return [];
}

// Aba Membros: lista com cargo, liga e status, Duelar (pop-up compartilhado), menu de cargo, convite e saída.
@Component({
  selector: 'app-guild-members-tab',
  standalone: true,
  imports: [PxDialog, PxIcon, SheetPreview, ChallengeDialog],
  host: { '(document:keydown.escape)': 'menuFor.set(null)', '(document:click)': 'menuFor.set(null)' },
  templateUrl: './members-tab.html',
  styleUrl: './members-tab.css'
})
export class GuildMembersTab {
  private readonly api = inject(GuildApi);

  readonly guild = input.required<GuildDetail>();
  readonly myId = input<string | null>(null);
  readonly changed = output<MyGuild>();
  readonly left = output<void>();

  readonly roleLabel = GUILD_ROLE_LABEL;
  readonly statusLabel = STATUS_LABEL;
  readonly menuFor = signal<string | null>(null);
  readonly confirm = signal<Confirm | null>(null);
  readonly challengeOf = signal<ChallengeTarget | null>(null);
  readonly inviteName = signal('');
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly canInvite = computed(() => this.guild().myRole !== 'Member');
  readonly mustTransfer = computed(() => this.guild().myRole === 'Leader' && this.guild().members.length > 1);

  actions(member: GuildMember): MemberAction[] {
    return memberActions(this.guild().myRole, this.myId(), member);
  }

  league(member: GuildMember): string {
    return leagueLabel(member.league, member.division);
  }

  canDuel(member: GuildMember): boolean {
    return member.userId !== this.myId() && member.presence === 'Online';
  }

  toggleMenu(member: GuildMember, event: Event): void {
    event.stopPropagation();
    this.menuFor.update(id => (id === member.userId ? null : member.userId));
  }

  act(member: GuildMember, action: MemberAction): void {
    this.menuFor.set(null);
    if (action === 'kick' || action === 'transfer') {
      this.confirm.set({ member, action });
      return;
    }
    this.run(this.api.setRole(member.userId, action === 'promote' ? 'Officer' : 'Member'), mine => this.changed.emit(mine));
  }

  confirmAction(): void {
    const c = this.confirm();
    if (!c) return;
    this.confirm.set(null);
    const request = c.action === 'kick' ? this.api.kick(c.member.userId) : this.api.setRole(c.member.userId, 'Leader');
    this.run(request, mine => {
      this.flash(c.action === 'kick' ? `${c.member.displayName} saiu da guilda.` : `${c.member.displayName} agora lidera a guilda.`);
      this.changed.emit(mine);
    });
  }

  duel(member: GuildMember): void {
    this.challengeOf.set({ userId: member.userId, displayName: member.displayName, league: member.league ?? null, skin: member.skin, kind: 'guild' });
  }

  invite(): void {
    const name = this.inviteName().trim().replace(/^@/, '');
    if (!name) return;
    this.run(this.api.invite(name), () => {
      this.inviteName.set('');
      this.flash(`Convite enviado para @${name}.`);
    });
  }

  leave(): void {
    if (this.mustTransfer()) {
      this.error.set('Passe a liderança para outro membro antes de sair.');
      return;
    }
    this.run(this.api.leave(), () => this.left.emit());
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
