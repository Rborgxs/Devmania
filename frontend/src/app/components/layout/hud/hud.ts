import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { PxIcon } from '../../../shared/px-icon/px-icon';

interface HudItem {
  label: string;
  icon: string;
  route: string;
}

// Barra de madeira presa ao rodapé das telas principais. O item ativo vira um botão de pergaminho levantado.
@Component({
  selector: 'app-hud',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, PxIcon],
  template: `
    <nav class="hud" aria-label="Navegação principal">
      @for (item of items; track item.route) {
        <a class="hud__item" [routerLink]="item.route" routerLinkActive="hud__item--active" ariaCurrentWhenActive="page">
          <app-px-icon [name]="item.icon" [size]="30" [stroke]="2" />
          <span class="hud__label">{{ item.label }}</span>
        </a>
      }
    </nav>
  `,
  styleUrl: './hud.css'
})
export class Hud {
  readonly items: HudItem[] = [
    { label: 'Masmorra', icon: 'key', route: '/masmorra' },
    { label: 'Arena', icon: 'swords', route: '/arena' },
    { label: 'Mapa', icon: 'map', route: '/mundo' },
    { label: 'Guilda', icon: 'shield', route: '/guilda' },
    { label: 'Configurações', icon: 'gear', route: '/configuracoes' }
  ];
}
