import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { LayoutService } from '../../../services/layout';
import { AuthService } from '../../../services/auth';

interface NavItem {
  label: string;
  icon: string;
  route: string;
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  host: { id: 'sidebar' },
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css'
})
export class Sidebar {
  layout = inject(LayoutService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  // Oficina e Veterinário abrem pelas portas do mapa; Ligas, pela Arena.
  mainItems: NavItem[] = [
    { label: 'Masmorra', icon: 'main_icon_sidebar', route: '/masmorra' },
    { label: 'Arena', icon: 'arena_icon_sidebar', route: '/arena' },
    { label: 'Mapa', icon: 'mapa_icon_sidebar', route: '/mundo' }
  ];

  bottomItems: NavItem[] = [{ label: 'Ajustes', icon: 'settings_icon_sidebar', route: '/configuracoes' }];

  logout(): void {
    this.authService.logout();
    this.router.navigateByUrl('/login');
  }
}