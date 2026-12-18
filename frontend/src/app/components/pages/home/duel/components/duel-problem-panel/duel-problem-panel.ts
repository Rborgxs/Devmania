import { Component, DestroyRef, PLATFORM_ID, computed, effect, inject, output, signal, untracked } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { DuelApi } from '../../../../../../core/api/duel-api';
import { DuelSession } from '../../../../../../services/duel-session';
import { AuthService } from '../../../../../../services/auth';
import { DuelChat } from '../duel-chat/duel-chat';
import { avatarSrc, difficultyLabel } from '../../duel-format';

type PanelTab = 'problem' | 'chat' | 'mentor';

/** Painel da esquerda: o problema da rodada, o chat e, na colocação, as falas do mestre. */
@Component({
  selector: 'app-duel-problem-panel',
  standalone: true,
  imports: [DuelChat],
  host: { id: 'duel-problem-panel' },
  templateUrl: './duel-problem-panel.html',
  styleUrl: './duel-problem-panel.css'
})
export class DuelProblemPanel {
  readonly session = inject(DuelSession);
  private readonly auth = inject(AuthService);

  readonly reportRequested = output<void>();

  readonly tab = signal<PanelTab>('problem');
  readonly unreadChat = signal(0);
  readonly unreadMentor = signal(0);

  readonly difficulty = computed(() => difficultyLabel(this.session.problem()?.difficulty));
  readonly fixDifficulty = computed(() => difficultyLabel(this.session.fix()?.difficulty));
  readonly styleDifficulty = computed(() => difficultyLabel(this.session.style()?.difficulty));

  /** Style: a imagem de referência como URL local (a rota pede o JWT, então vem pelo HttpClient). */
  readonly referenceUrl = signal<string | null>(null);
  private readonly api = inject(DuelApi);
  readonly master = computed(() => this.auth.player()?.master ?? null);
  readonly masterAvatar = computed(() => avatarSrc(this.master()?.imageUrl));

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

    // Contadores de não lidas nas abas que não estão abertas.
    let chatSeen = 0;
    let mentorSeen = 0;
    effect(() => {
      const count = this.session.chat().length;
      untracked(() => {
        if (this.tab() !== 'chat') this.unreadChat.update(n => n + Math.max(0, count - chatSeen));
        chatSeen = count;
      });
    });
    effect(() => {
      const count = this.session.mentor().length;
      untracked(() => {
        if (this.tab() !== 'mentor') this.unreadMentor.update(n => n + Math.max(0, count - mentorSeen));
        mentorSeen = count;
      });
    });
    // Na colocação, o painel abre no mestre quando ele fala pela primeira vez.
    effect(() => {
      if (this.session.isPlacement() && this.session.mentor().length === 1) {
        untracked(() => this.open('mentor'));
      }
    });
  }

  open(tab: PanelTab): void {
    this.tab.set(tab);
    if (tab === 'chat') this.unreadChat.set(0);
    if (tab === 'mentor') this.unreadMentor.set(0);
  }
}
