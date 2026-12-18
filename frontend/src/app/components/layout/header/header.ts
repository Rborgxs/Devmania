import { Component, inject } from '@angular/core';
import { WalletService } from '../../../services/wallet';
import { SocialService } from '../../../services/social';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [],
  host: { id: 'header' },
  templateUrl: './header.html',
  styleUrl: './header.css'
})
export class Header {
  readonly coins = inject(WalletService).coins;
  readonly social = inject(SocialService);
}
