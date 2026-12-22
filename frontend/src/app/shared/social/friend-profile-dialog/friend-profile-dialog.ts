import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { PlayerApi } from '../../../core/api/player-api';
import { FriendProfileDto } from '../../../core/api/api.models';
import { toApiError } from '../../../core/api/api-error';
import { PxDialog } from '../../px-dialog/px-dialog';
import { PxIcon } from '../../px-icon/px-icon';
import { SheetPreview } from '../../sheet-preview/sheet-preview';
import { leagueLabel } from '../../league-label';
import { masterProfileSrc } from '../../../components/pages/home/duel/duel-format';
import { MODE_COLOR, agoLabel } from '../social-format';
import { ChallengeTarget } from '../challenge-dialog/challenge-dialog';

const RATING_MAX = 1100;

// Perfil de um amigo: skin, liga, rating por modo, números, o placar dos amistosos e as ações (desafiar, convidar, remover).
@Component({
  selector: 'app-friend-profile-dialog',
  standalone: true,
  imports: [PxDialog, PxIcon, SheetPreview, DecimalPipe],
  templateUrl: './friend-profile-dialog.html',
  styleUrl: './friend-profile-dialog.css'
})
export class FriendProfileDialog implements OnInit {
  readonly userId = input.required<string>();
  // Falso quando o amigo já está nesta casa.
  readonly canInviteHome = input(true);
  readonly canRemove = input(true);
  readonly closed = output<void>();
  readonly challenge = output<ChallengeTarget>();
  readonly inviteHome = output<string>();
  readonly remove = output<void>();

  private readonly api = inject(PlayerApi);

  readonly data = signal<FriendProfileDto | null>(null);
  readonly error = signal<string | null>(null);
  readonly confirmRemove = signal(false);

  readonly p = computed(() => this.data()?.profile ?? null);
  readonly offline = computed(() => this.data()?.presence === 'Offline');
  readonly inDuel = computed(() => this.data()?.presence === 'InDuel');

  readonly where = computed(() => {
    const d = this.data();
    if (!d) return '';
    if (d.presence === 'InDuel') return 'Em duelo';
    if (d.presence === 'Online') return d.where ?? 'Online';
    return d.lastSeenAt ? `Offline · ${agoLabel(d.lastSeenAt)}` : 'Offline';
  });

  readonly bars = computed(() => {
    const p = this.p();
    if (!p) return [];
    const unlocked = p.league.unlockedModes;
    return [
      { key: 'Overall', label: 'Geral', value: p.ratings.overall === null ? null : Math.round(p.ratings.overall), locked: false },
      { key: 'Fit', label: 'Feat', value: p.ratings.fit, locked: !unlocked.includes('Fit') },
      { key: 'Fix', label: 'Fix', value: p.ratings.fix, locked: !unlocked.includes('Fix') },
      { key: 'Style', label: 'Style', value: p.ratings.style, locked: !unlocked.includes('Style') }
    ];
  });

  readonly colors = MODE_COLOR as Record<string, string>;
  readonly masterImage = computed(() => masterProfileSrc(this.p()?.master?.imageUrl));

  ngOnInit(): void {
    this.api.friendProfile(this.userId()).subscribe({
      next: data => this.data.set(data),
      error: err => this.error.set(toApiError(err).message)
    });
  }

  league(): string {
    const p = this.p();
    return p ? leagueLabel(p.league.league, p.league.division) : '';
  }

  width(value: number | null): number {
    return value === null ? 0 : Math.max(0, Math.min(100, (value / RATING_MAX) * 100));
  }

  date(iso: string): string {
    const d = new Date(iso);
    return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
  }

  winRate(): string {
    const r = this.data()?.winRate;
    return r === null || r === undefined ? '—' : `${Math.round(r * 100)}%`;
  }

  askChallenge(): void {
    const p = this.p();
    if (!p) return;
    this.challenge.emit({ userId: p.userId, displayName: p.displayName, league: p.league.league, skin: p.skin });
  }
}
