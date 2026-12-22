import { Component, OnInit, computed, inject, output, signal } from '@angular/core';
import { PlayerApi } from '../../../core/api/player-api';
import { LedgerCurrency, LedgerPageDto } from '../../../core/api/api.models';
import { toApiError } from '../../../core/api/api-error';
import { WalletService } from '../../../services/wallet';
import { PxDialog } from '../../../shared/px-dialog/px-dialog';
import { PxIcon } from '../../../shared/px-icon/px-icon';
import { thousands } from '../../../shared/league-label';

export type TreasureTab = 'all' | 'Gold' | 'Jewel';

export const LEDGER_PAGE_SIZE = 7;

const TAB_CURRENCY: Record<TreasureTab, LedgerCurrency | null> = { all: null, Gold: 'Gold', Jewel: 'Jewel' };

// Pop-up "Tesouro": saldos, histórico do livro-razão e o mercado de joias (ainda fechado).
@Component({
  selector: 'app-treasure-dialog',
  standalone: true,
  imports: [PxDialog, PxIcon],
  templateUrl: './treasure-dialog.html',
  styleUrl: './treasure-dialog.css'
})
export class TreasureDialog implements OnInit {
  private readonly api = inject(PlayerApi);
  readonly wallet = inject(WalletService);
  readonly closed = output<void>();

  readonly tabs: { id: TreasureTab; label: string }[] = [
    { id: 'all', label: 'Histórico' },
    { id: 'Gold', label: 'Só ouro' },
    { id: 'Jewel', label: 'Só joias' }
  ];
  readonly packs = [50, 120, 300];
  readonly fmt = thousands;
  readonly day = dayLabel;

  readonly tab = signal<TreasureTab>('all');
  readonly page = signal(1);
  readonly data = signal<LedgerPageDto | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly hasOlder = computed(() => {
    const d = this.data();
    return !!d && d.page * d.pageSize < d.total;
  });

  ngOnInit(): void {
    this.load();
  }

  select(tab: TreasureTab): void {
    if (tab === this.tab()) return;
    this.tab.set(tab);
    this.page.set(1);
    this.load();
  }

  older(): void {
    this.page.update(p => p + 1);
    this.load();
  }

  newer(): void {
    this.page.update(p => Math.max(1, p - 1));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.ledger(TAB_CURRENCY[this.tab()], this.page(), LEDGER_PAGE_SIZE).subscribe({
      next: data => {
        this.data.set(data);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  // Seta ← e → trocam de aba, como pede o padrão de abas.
  onTabKey(event: KeyboardEvent, index: number): void {
    if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft') return;
    event.preventDefault();
    const next = (index + (event.key === 'ArrowRight' ? 1 : -1) + this.tabs.length) % this.tabs.length;
    this.select(this.tabs[next].id);
    (event.currentTarget as HTMLElement).parentElement?.querySelectorAll<HTMLElement>('[role="tab"]')[next]?.focus();
  }

  amount(value: number): string {
    return `${value > 0 ? '+' : '−'}${thousands(Math.abs(value))}`;
  }
}

// "hoje", "ontem" ou "dd/mm" no fuso do navegador.
export function dayLabel(iso: string, now = new Date()): string {
  const date = new Date(iso);
  const start = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
  const days = Math.round((start(now) - start(date)) / 86_400_000);
  if (days === 0) return 'hoje';
  if (days === 1) return 'ontem';
  return `${String(date.getDate()).padStart(2, '0')}/${String(date.getMonth() + 1).padStart(2, '0')}`;
}
