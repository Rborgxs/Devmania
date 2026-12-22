import { Component, OnInit, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { TopBar } from '../top-bar/top-bar';
import { Hud } from '../hud/hud';
import { InboxPanel } from '../inbox-panel/inbox-panel';
import { ProfileDialog } from '../profile-dialog/profile-dialog';
import { TreasureDialog } from '../treasure-dialog/treasure-dialog';
import { AuthService } from '../../../services/auth';
import { HomeDialogs } from '../../../services/home-dialogs';
import { LayoutService } from '../../../services/layout';

// Layout das telas principais: topo (perfil, inbox e Tesouro), a página e a HUD presa ao rodapé.
// As telas de jogo (quest, duelo, colocação) ficam fora dele.
@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [RouterOutlet, TopBar, Hud, InboxPanel, ProfileDialog, TreasureDialog],
  host: { id: 'main-layout' },
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.css'
})
export class MainLayout implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly dialogs = inject(HomeDialogs);
  private readonly layout = inject(LayoutService);

  // `data` da rota: `backdrop` (fundo próprio), `fullBleed` (sem margem), `scroll` (tela comprida que rola por dentro)
  // `hud: false` (sem a HUD) e `top: false` (sem o topo, como no mapa).
  private readonly data = toSignal(
    this.router.events.pipe(
      filter(e => e instanceof NavigationEnd),
      startWith(null),
      map(() => {
        let route = this.router.routerState.snapshot.root;
        while (route.firstChild) route = route.firstChild;
        return route.data ?? {};
      })
    ),
    { initialValue: {} as Record<string, unknown> }
  );

  readonly backdrop = computed(() => (this.data()['backdrop'] as string | undefined) ?? 'default');
  readonly fullBleed = computed(() => this.data()['fullBleed'] === true);
  readonly scroll = computed(() => this.data()['scroll'] === true);
  readonly topVisible = computed(() => this.data()['top'] !== false);
  readonly hudVisible = computed(() => this.data()['hud'] !== false && !this.layout.hudHidden());

  ngOnInit(): void {
    // Sessão salva: busca saldo, ofensiva e inbox atualizados.
    if (this.auth.isAuthenticated() && this.auth.player() === null) {
      this.auth.refreshPlayer().subscribe({ error: () => undefined });
    }
  }
}
