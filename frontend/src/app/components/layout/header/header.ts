import { Component, inject, signal } from '@angular/core';
import { WalletService } from '../../../services/wallet';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [],
  host: { id: 'header' },
  templateUrl: './header.html',
  styleUrl: './header.css'
})
export class Header {
  /** Saldo de ouro vindo da API (livro-razão). */
  readonly coins = inject(WalletService).coins;

  // A sequência de dias ainda não existe na API; segue como dado de exemplo.
  streak = signal(5);
}
