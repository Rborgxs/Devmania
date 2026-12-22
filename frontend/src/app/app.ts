import { Component, effect, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth';
import { SocialRealtime } from './services/social-realtime';
import { PreferencesService } from './services/preferences';
import { IncomingChallenge } from './shared/social/incoming-challenge/incoming-challenge';
import { SoundService } from './services/sfx';
import { MusicService } from './services/music';

// Clique em botão (ou link com cara de botão) toca o "click"; quem já tem appSfx toca o próprio som.
export const CLICKABLE = 'button, a.px-btn, [role="tab"], [role="menuitem"]';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, IncomingChallenge],
  host: { '(document:click)': 'onClick($event)' },
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly title = signal('devmania');
  private readonly auth = inject(AuthService);
  private readonly social = inject(SocialRealtime);
  // Aplica as preferências locais (acessibilidade, escala do texto) assim que o app abre.
  private readonly prefs = inject(PreferencesService);
  private readonly sound = inject(SoundService);
  // A música começa no primeiro gesto do jogador e acompanha a tela.
  private readonly music = inject(MusicService);

  constructor() {
    // Com sessão, a conexão social fica aberta (presença e desafios de amigos); sem sessão, fecha.
    effect(() => {
      const userId = this.auth.player()?.userId;
      if (userId) this.social.connect(userId);
      else this.social.disconnect();
    });
  }

  onClick(event: MouseEvent): void {
    const target = event.target instanceof Element ? event.target.closest(CLICKABLE) : null;
    if (!target || target.hasAttribute('appsfx') || target.hasAttribute('data-no-sfx')) return;
    if ((target as HTMLButtonElement).disabled || target.getAttribute('aria-disabled') === 'true') return;
    this.sound.play('click');
  }
}
