import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class WalletService {
  coins = signal(0);
  jewels = signal(0);

  setBalance(gold: number, jewels?: number): void {
    this.coins.set(gold);
    if (jewels !== undefined) {
      this.jewels.set(jewels);
    }
  }

  hasEnough(amount: number, currency: 'Gold' | 'Jewel' = 'Gold'): boolean {
    return (currency === 'Gold' ? this.coins() : this.jewels()) >= amount;
  }
}
