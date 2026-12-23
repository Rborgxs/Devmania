import { Component, DestroyRef, PLATFORM_ID, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { DuelApi } from '../../../../../../core/api/duel-api';
import { DuelSession } from '../../../../../../services/duel-session';
import { AuthService } from '../../../../../../services/auth';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';
import { PxDialog } from '../../../../../../shared/px-dialog/px-dialog';
import { difficultyLabel, masterProfileSrc } from '../../duel-format';
import { SfxDirective } from '../../../../../../shared/sfx/sfx.directive';

// Pergaminho do problema (sem abas nem dicas) e, embaixo, Chat e Denunciar.
@Component({
  selector: 'app-duel-problem-panel',
  standalone: true,
  imports: [PxIcon, SfxDirective, PxDialog],
  host: { id: 'duel-problem-panel' },
  templateUrl: './duel-problem-panel.html',
  styleUrl: './duel-problem-panel.css'
})
export class DuelProblemPanel {
  readonly session = inject(DuelSession);
  private readonly auth = inject(AuthService);

  readonly unreadChat = input(0);
  readonly chatRequested = output<void>();
  readonly reportRequested = output<void>();

  readonly difficulty = computed(() => difficultyLabel(this.session.problem()?.difficulty));
  readonly fixDifficulty = computed(() => difficultyLabel(this.session.fix()?.difficulty));
  readonly styleDifficulty = computed(() => difficultyLabel(this.session.style()?.difficulty));

  readonly referenceUrl = signal<string | null>(null);
  // Referência do Style aberta em tela cheia.
  readonly referenceOpen = signal(false);
  private readonly api = inject(DuelApi);
  readonly master = computed(() => this.auth.player()?.master ?? null);
  readonly masterAvatar = computed(() => masterProfileSrc(this.master()?.imageUrl));

  // Denunciar: só contra outro jogador e uma vez por partida.
  readonly canReport = computed(() => {
    const opponent = this.session.opponent();
    return opponent !== null && !opponent.isBot && !this.session.reported();
  });

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      const destroyRef = inject(DestroyRef);
      effect(onCleanup => {
        const url = this.session.style()?.imageUrl;
        untracked(() => this.referenceUrl.set(null));
        if (!url) return;
        let objectUrl: string | null = null;
        const subscription = this.api.styleImage(url).subscribe({
          next: blob => {
            objectUrl = URL.createObjectURL(blob);
            this.referenceUrl.set(objectUrl);
          },
          error: () => this.session.notify('error', 'Não foi possível carregar a tela de referência.')
        });
        onCleanup(() => {
          subscription.unsubscribe();
          if (objectUrl) URL.revokeObjectURL(objectUrl);
        });
      });
      destroyRef.onDestroy(() => this.referenceUrl.set(null));
    }
  }
}
