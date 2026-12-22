import { Component, computed, inject } from '@angular/core';
import { AuthService } from '../../../services/auth';
import { WalletService } from '../../../services/wallet';
import { SocialService } from '../../../services/social';
import { HomeDialogs } from '../../../services/home-dialogs';
import { PreferencesService } from '../../../services/preferences';
import { PxIcon } from '../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../shared/sheet-preview/sheet-preview';
import { leagueLabel, thousands } from '../../../shared/league-label';

// Topo das telas principais: avatar (abre o perfil), inbox e o botão do Tesouro (ouro e joias).
@Component({
  selector: 'app-top-bar',
  standalone: true,
  imports: [PxIcon, SheetPreview],
  templateUrl: './top-bar.html',
  styleUrl: './top-bar.css'
})
export class TopBar {
  private readonly auth = inject(AuthService);
  readonly wallet = inject(WalletService);
  readonly social = inject(SocialService);
  readonly dialogs = inject(HomeDialogs);
  private readonly prefs = inject(PreferencesService);
  readonly muted = computed(() => this.prefs.prefs().muted);

  readonly player = this.auth.player;
  readonly fmt = thousands;
  readonly name = computed(() => this.player()?.displayName ?? '');
  readonly skin = computed(() => this.player()?.skin ?? null);
  readonly league = computed(() => {
    const league = this.player()?.league;
    return leagueLabel(league?.league, league?.division);
  });

  // Mudo geral (música e efeitos); os volumes ficam nas Configurações.
  toggleMute(): void {
    this.prefs.set('muted', !this.muted());
  }
}
