import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Sidebar } from '../sidebar/sidebar';
import { Header } from '../header/header';
import { LayoutService } from '../../../services/layout';
import { AuthService } from '../../../services/auth';

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [RouterOutlet, Sidebar, Header],
  host: { id: 'main-layout' },
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.css'
})
export class MainLayout implements OnInit {
  layout = inject(LayoutService);
  private readonly auth = inject(AuthService);

  ngOnInit(): void {
    // Ao reabrir o jogo com a sessão salva, busca saldo e perfil atualizados no servidor.
    if (this.auth.isAuthenticated() && this.auth.player() === null) {
      this.auth.refreshPlayer().subscribe({ error: () => undefined });
    }
  }
}
