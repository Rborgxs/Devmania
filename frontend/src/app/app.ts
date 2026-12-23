import { Component, DestroyRef, afterNextRender, effect, inject, signal } from '@angular/core';
import { NavigationCancel, NavigationEnd, NavigationError, NavigationStart, Router, RouterOutlet } from '@angular/router';
import { LoadingScreen } from './shared/loading-screen/loading-screen';
import { AuthService } from './services/auth';
import { SocialRealtime } from './services/social-realtime';
import { PreferencesService } from './services/preferences';
import { IncomingChallenge } from './shared/social/incoming-challenge/incoming-challenge';
import { SoundService } from './services/sfx';
import { MusicService } from './services/music';

// Troca de rota que passa disso mostra a tela de loading.
export const ROUTE_LOADING_DELAY_MS = 250;

// Todo clique em algo clicável toca o "click" (botões, links, itens da HUD, abas, chaves, cards);
// quem já tem appSfx toca o próprio som.
export const CLICKABLE = 'button, a[href], [role="button"], [role="tab"], [role="menuitem"], [role="radio"], [role="switch"], [role="option"], summary, select, input[type="checkbox"], input[type="radio"], label[for]';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, IncomingChallenge, LoadingScreen],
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
  private readonly router = inject(Router);

  // Troca de rota demorada (chunk pesado: Phaser, Monaco, duelo): a tela de loading aparece depois de ROUTE_LOADING_DELAY_MS.
  readonly routeLoading = signal(false);
  private routeTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    // Sons da interface prontos antes do primeiro clique (também depois do F5).
    afterNextRender(() => this.sound.warmUp());
    const navigation = this.router.events.subscribe(event => {
      if (event instanceof NavigationStart) {
        this.clearRouteTimer();
        this.routeTimer = setTimeout(() => this.routeLoading.set(true), ROUTE_LOADING_DELAY_MS);
      } else if (event instanceof NavigationEnd || event instanceof NavigationCancel || event instanceof NavigationError) {
        this.clearRouteTimer();
        this.routeLoading.set(false);
      }
    });
    inject(DestroyRef).onDestroy(() => {
      navigation.unsubscribe();
      this.clearRouteTimer();
    });
    // Com sessão, a conexão social fica aberta (presença e desafios de amigos); sem sessão, fecha.
    effect(() => {
      const userId = this.auth.player()?.userId;
      if (userId) this.social.connect(userId);
      else this.social.disconnect();
    });
  }

  private clearRouteTimer(): void {
    if (this.routeTimer) clearTimeout(this.routeTimer);
    this.routeTimer = null;
  }

  onClick(event: MouseEvent): void {
    const target = event.target instanceof Element ? event.target.closest(CLICKABLE) : null;
    if (!target || target.hasAttribute('appsfx') || target.hasAttribute('data-no-sfx')) return;
    if ((target as HTMLButtonElement).disabled || target.getAttribute('aria-disabled') === 'true') return;
    this.sound.play('click');
  }
}
