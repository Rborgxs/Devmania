import { AfterViewInit, Component, ElementRef, OnDestroy, PLATFORM_ID, inject, input, output, viewChild } from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { PxIcon } from '../px-icon/px-icon';
import { SoundService } from '../../services/sfx';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

// Diálogo do tema: fundo escurecido, madeira e ×. Fecha com Esc e clique fora; o foco fica preso dentro
// e volta para quem abriu.
@Component({
  selector: 'app-px-dialog',
  standalone: true,
  imports: [PxIcon],
  host: { '(document:keydown)': 'onKeydown($event)' },
  template: `
    <div class="backdrop" (click)="closed.emit()" data-testid="dialog-backdrop"></div>
    <div #box class="dialog px-wood" role="dialog" aria-modal="true" [attr.aria-labelledby]="labelledBy()"
      [style.width]="width()" tabindex="-1">
      <button type="button" class="px-icon-btn dialog__close" aria-label="Fechar" (click)="closed.emit()">
        <app-px-icon name="close" [size]="18" />
      </button>
      <ng-content />
    </div>
  `,
  styleUrl: './px-dialog.css'
})
export class PxDialog implements AfterViewInit, OnDestroy {
  readonly labelledBy = input.required<string>();
  readonly width = input('min(1100px, 94vw)');
  readonly closed = output<void>();

  private readonly box = viewChild.required<ElementRef<HTMLElement>>('box');
  private readonly document = inject(DOCUMENT);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private opener: HTMLElement | null = null;
  private readonly sound = inject(SoundService);

  ngAfterViewInit(): void {
    if (!this.browser) return;
    this.sound.play('open');
    this.opener = this.document.activeElement as HTMLElement | null;
    const first = this.focusables()[1] ?? this.focusables()[0];
    (first ?? this.box().nativeElement).focus();
  }

  ngOnDestroy(): void {
    // Fechar por ×, Esc, clique fora ou Voltar: todos passam por aqui.
    if (this.browser) this.sound.play('close');
    if (this.browser && this.opener?.isConnected) {
      this.opener.focus();
    }
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.closed.emit();
      return;
    }

    if (event.key !== 'Tab') return;
    const items = this.focusables();
    if (items.length === 0) return;

    const first = items[0];
    const last = items[items.length - 1];
    const active = this.document.activeElement;
    const inside = this.box().nativeElement.contains(active);
    if (event.shiftKey && (active === first || !inside)) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && (active === last || !inside)) {
      event.preventDefault();
      first.focus();
    }
  }

  private focusables(): HTMLElement[] {
    return Array.from(this.box().nativeElement.querySelectorAll<HTMLElement>(FOCUSABLE));
  }
}
