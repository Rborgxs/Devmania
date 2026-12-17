import { Injectable, signal } from '@angular/core';

/**
 * Saldo de ouro mostrado na tela. O valor de verdade fica no servidor (livro-razão):
 * aqui só se guarda o último saldo que a API devolveu.
 */
@Injectable({ providedIn: 'root' })
export class WalletService {
  coins = signal(0);

  setBalance(gold: number): void {
    this.coins.set(gold);
  }

  hasEnough(amount: number): boolean {
    return this.coins() >= amount;
  }

  /**
   * Usado só pelas telas que ainda têm dados de exemplo (loja, perfil). As compras de verdade
   * passam pela API, que devolve o saldo novo via {@link setBalance}.
   */
  spend(amount: number): void {
    if (this.hasEnough(amount)) {
      this.coins.update(c => c - amount);
    }
  }
}
