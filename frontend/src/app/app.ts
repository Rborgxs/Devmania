import { Component, effect, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth';
import { SocialRealtime } from './services/social-realtime';
import { PreferencesService } from './services/preferences';
import { IncomingChallenge } from './shared/social/incoming-challenge/incoming-challenge';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, IncomingChallenge],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly title = signal('devmania');
  private readonly auth = inject(AuthService);
  private readonly social = inject(SocialRealtime);
  // Aplica as preferências locais (acessibilidade, escala do texto) assim que o app abre.
  private readonly prefs = inject(PreferencesService);

  constructor() {
    // Com sessão, a conexão social fica aberta (presença e desafios de amigos); sem sessão, fecha.
    effect(() => {
      const userId = this.auth.player()?.userId;
      if (userId) this.social.connect(userId);
      else this.social.disconnect();
    });
  }
}
