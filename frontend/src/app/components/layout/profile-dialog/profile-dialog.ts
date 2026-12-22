import { Component, OnInit, computed, inject, output, signal } from '@angular/core';
import { Router } from '@angular/router';
import { PlayerApi } from '../../../core/api/player-api';
import { GameModeName, PlayerProfileDto } from '../../../core/api/api.models';
import { toApiError } from '../../../core/api/api-error';
import { PxDialog } from '../../../shared/px-dialog/px-dialog';
import { PxIcon } from '../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../shared/sheet-preview/sheet-preview';
import { leagueLabel } from '../../../shared/league-label';
import { masterProfileSrc } from '../../pages/home/duel/duel-format';

// A barra de rating vai até a faixa de Cristal.
export const RATING_BAR_MAX = 1100;

interface RatingBar {
  key: 'overall' | 'fit' | 'fix' | 'style';
  label: string;
  value: number | null;
  locked: boolean;
}

@Component({
  selector: 'app-profile-dialog',
  standalone: true,
  imports: [PxDialog, PxIcon, SheetPreview],
  templateUrl: './profile-dialog.html',
  styleUrl: './profile-dialog.css'
})
export class ProfileDialog implements OnInit {
  private readonly api = inject(PlayerApi);
  private readonly router = inject(Router);
  readonly closed = output<void>();

  readonly profile = signal<PlayerProfileDto | null>(null);
  readonly error = signal<string | null>(null);

  readonly league = computed(() => {
    const p = this.profile();
    return p ? leagueLabel(p.league.league, p.league.division).toUpperCase() : '';
  });

  readonly bars = computed<RatingBar[]>(() => {
    const p = this.profile();
    if (!p) return [];
    const unlocked = (mode: GameModeName) => p.league.unlockedModes.includes(mode);
    return [
      { key: 'overall', label: 'Geral', value: p.ratings.overall === null ? null : Math.round(p.ratings.overall), locked: false },
      { key: 'fit', label: 'Feat', value: p.ratings.fit, locked: !unlocked('Fit') },
      { key: 'fix', label: 'Fix', value: p.ratings.fix, locked: !unlocked('Fix') },
      { key: 'style', label: 'Style', value: p.ratings.style, locked: !unlocked('Style') }
    ];
  });

  readonly masterImage = computed(() => masterProfileSrc(this.profile()?.master?.imageUrl));

  readonly petStatus = computed(() => {
    const pet = this.profile()?.pet;
    if (!pet) return '';
    return `${pet.sad ? 'Triste' : 'Feliz'} · cuidado ${sinceLabel(pet.lastCaredAt)}`;
  });

  ngOnInit(): void {
    this.api.profile().subscribe({
      next: profile => this.profile.set(profile),
      error: err => this.error.set(toApiError(err).message)
    });
  }

  width(value: number | null): number {
    if (value === null) return 0;
    return Math.max(0, Math.min(100, (value / RATING_BAR_MAX) * 100));
  }

  date(iso: string, withYear = false): string {
    const d = new Date(iso);
    const dd = String(d.getDate()).padStart(2, '0');
    const mm = String(d.getMonth() + 1).padStart(2, '0');
    return withYear ? `${dd}/${mm}/${d.getFullYear()}` : `${dd}/${mm}`;
  }

  editProfile(): void {
    this.closed.emit();
    void this.router.navigateByUrl('/configuracoes');
  }

  changeSkin(): void {
    this.closed.emit();
    void this.router.navigate(['/mundo'], { queryParams: { casa: 1 } });
  }
}

// "há 2 h", "há 5 min", "há 3 dias".
export function sinceLabel(iso: string, now = Date.now()): string {
  const minutes = Math.max(0, Math.floor((now - new Date(iso).getTime()) / 60000));
  if (minutes < 60) return minutes <= 1 ? 'agora há pouco' : `há ${minutes} min`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `há ${hours} h`;
  const days = Math.floor(hours / 24);
  return days === 1 ? 'há 1 dia' : `há ${days} dias`;
}
