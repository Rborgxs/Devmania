import { Injectable, signal } from '@angular/core';

/**
 * Saldos de ouro e joias mostrados na tela. O valor de verdade fica no servidor (livro-razão):
 * aqui só se guarda o último saldo que a API devolveu.
 */
@Injectable({ providedIn: 'root' })
export class WalletService {
  coins = signal(0);
  jewels = signal(0);

  /** Sem <code>jewels</code>, o saldo de joias fica como está (o pop-up do duelo só traz o ouro). */
  setBalance(gold: number, jewels?: number): void {
    this.coins.set(gold);
    if (jewels !== undefined) {
      this.jewels.set(jewels);
    }
  }

  hasEnough(amount: number, currency: 'Gold' | 'Jewel' = 'Gold'): boolean {
    return (currency === 'Gold' ? this.coins() : this.jewels()) >= amount;
  }

  /**
   * Usado só pelas telas que ainda têm dados de exemplo (Academia, mentor). As compras de verdade
   * passam pela API, que devolve o saldo novo via {@link setBalance}.
   */
  spend(amount: number): void {
    if (this.hasEnough(amount)) {
      this.coins.update(c => c - amount);
    }
  }
}
