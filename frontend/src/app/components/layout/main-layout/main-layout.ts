import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Sidebar } from '../sidebar/sidebar';
import { Header } from '../header/header';
import { InboxPanel } from '../inbox-panel/inbox-panel';
import { LayoutService } from '../../../services/layout';
import { AuthService } from '../../../services/auth';

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [RouterOutlet, Sidebar, Header, InboxPanel],
  host: { id: 'main-layout' },
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.css'
})
export class MainLayout implements OnInit {
  layout = inject(LayoutService);
  private readonly auth = inject(AuthService);

  ngOnInit(): void {
    // Sessão salva: busca saldo, ofensiva e inbox atualizados.
    if (this.auth.isAuthenticated() && this.auth.player() === null) {
      this.auth.refreshPlayer().subscribe({ error: () => undefined });
    }
  }
}
