import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type Currency = 'Gold' | 'Jewel';

// "120 de ouro", "1 joia", "3 joias": o valor real, sempre (nunca "Faltam X").
export function formatPrice(amount: number, currency: Currency = 'Gold'): string {
  if (currency === 'Gold') return `${amount} de ouro`;
  return `${amount} ${amount === 1 ? 'joia' : 'joias'}`;
}

// Tooltip do botão desabilitado: "Falta ouro: você tem 45 de 120."
export function shortfallTitle(price: number, balance: number, currency: Currency = 'Gold'): string {
  const what = currency === 'Gold' ? 'Falta ouro' : 'Faltam joias';
  return `${what}: você tem ${balance} de ${price}.`;
}

// Saldo em vermelho ao lado de um botão de compra desabilitado por falta de ouro ou joias.
@Component({
  selector: 'app-price-shortfall',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'price-shortfall', '[attr.title]': 'title()', role: 'note' },
  template: `<span class="price-shortfall__label">Você tem</span> <span class="price-shortfall__balance">{{ label() }}</span>`,
  styles: `
    :host {
      display: inline-flex;
      align-items: baseline;
      gap: 0.3em;
      font-family: var(--font-ui);
      font-size: 0.95rem;
      color: var(--px-muted, #b9a581);
      white-space: nowrap;
    }
    .price-shortfall__balance { font-family: var(--font-num); font-size: 1.15em; color: var(--px-error, #e05a4a); }
  `
})
export class PriceShortfall {
  readonly price = input.required<number>();
  readonly balance = input.required<number>();
  readonly currency = input<Currency>('Gold');

  readonly label = computed(() => formatPrice(this.balance(), this.currency()));
  readonly title = computed(() => shortfallTitle(this.price(), this.balance(), this.currency()));
}
