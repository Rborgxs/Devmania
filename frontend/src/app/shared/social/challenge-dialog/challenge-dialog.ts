import { Component, DestroyRef, PLATFORM_ID, computed, effect, inject, input, output, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { GameMode } from '../../../core/api/duel.models';
import { League } from '../../../core/api/api.models';
import { AuthService } from '../../../services/auth';
import { SocialRealtime } from '../../../services/social-realtime';
import { PxDialog } from '../../px-dialog/px-dialog';
import { PxIcon } from '../../px-icon/px-icon';
import { SheetPreview } from '../../sheet-preview/sheet-preview';
import { MODE_COLOR, MODE_UNLOCK } from '../social-format';

const LEAGUE_ORDER: League[] = ['Madeira', 'Pedra', 'Safira', 'Rubi', 'Ametista', 'Diamante', 'Cristal'];

export interface ChallengeTarget {
  userId: string;
  displayName: string;
  league: League | null;
  skin?: string | null;
}

interface ModeOption {
  id: 'Overall' | GameMode;
  label: string;
  mode: GameMode;
  locked: boolean;
}

export function modeUnlocked(league: League | null | undefined, mode: GameMode): boolean {
  if (!league) return mode === 'Fit';
  return LEAGUE_ORDER.indexOf(league) >= LEAGUE_ORDER.indexOf(MODE_UNLOCK[mode]);
}

// Desafiar um amigo: os dois jogadores na faixa azul × vermelho, o modo (liberado para os dois) e a espera da resposta.
@Component({
  selector: 'app-challenge-dialog',
  standalone: true,
  imports: [PxDialog, PxIcon, SheetPreview],
  templateUrl: './challenge-dialog.html',
  styleUrl: './challenge-dialog.css'
})
export class ChallengeDialog {
  readonly target = input.required<ChallengeTarget>();
  readonly closed = output<void>();

  private readonly auth = inject(AuthService);
  readonly social = inject(SocialRealtime);
  private readonly now = signal(Date.now());

  readonly me = this.auth.player;
  readonly choice = signal<'Overall' | GameMode>('Overall');
  readonly sending = signal(false);

  readonly options = computed<ModeOption[]>(() => {
    const mine = this.me()?.league.league ?? null;
    const theirs = this.target().league;
    const both = (mode: GameMode) => modeUnlocked(mine, mode) && modeUnlocked(theirs, mode);
    // "Geral" não é um modo do servidor: o duelo geral é no Fit.
    return [
      { id: 'Overall', label: 'Geral', mode: 'Fit', locked: !both('Fit') },
      { id: 'Fit', label: 'Fit', mode: 'Fit', locked: !both('Fit') },
      { id: 'Fix', label: 'Fix', mode: 'Fix', locked: !both('Fix') },
      { id: 'Style', label: 'Style', mode: 'Style', locked: !both('Style') }
    ];
  });

  readonly colors = MODE_COLOR;
  readonly outgoing = computed(() => {
    const out = this.social.outgoing();
    return out && out.challenge.toUserId === this.target().userId ? out : null;
  });

  readonly secondsLeft = computed(() => {
    const out = this.outgoing();
    return out ? Math.max(0, Math.ceil((Date.parse(out.challenge.expiresAt) - this.now()) / 1000)) : 0;
  });

  readonly clock = computed(() => {
    const s = this.secondsLeft();
    return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
  });

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      const timer = setInterval(() => this.now.set(Date.now()), 1000);
      inject(DestroyRef).onDestroy(() => clearInterval(timer));
    }
    effect(() => {
      if (this.outgoing()?.state === 'waiting' && this.secondsLeft() === 0) this.social.markExpired();
    });
  }

  async send(): Promise<void> {
    const option = this.options().find(o => o.id === this.choice());
    if (!option || option.locked || this.sending()) return;
    this.sending.set(true);
    try {
      await this.social.send(this.target().userId, option.mode);
    } catch {
      // O erro fica em social.error().
    } finally {
      this.sending.set(false);
    }
  }

  cancelInvite(): void {
    this.social.cancelOutgoing();
  }

  close(): void {
    if (this.outgoing()?.state === 'waiting') this.social.cancelOutgoing();
    else this.social.clearOutgoing();
    this.closed.emit();
  }
}
