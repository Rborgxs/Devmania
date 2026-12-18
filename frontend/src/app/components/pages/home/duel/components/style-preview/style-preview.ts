import { Component, DestroyRef, ElementRef, PLATFORM_ID, afterNextRender, computed, inject, input, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';

/**
 * CSP da prévia: nada de rede nem de script; só o CSS e as imagens embutidas no próprio HTML. Junto
 * com o iframe sem permissões (sandbox vazio, origem isolada), o HTML de qualquer jogador fica preso
 * dentro da prévia.
 */
const PREVIEW_CSP = "default-src 'none'; style-src 'unsafe-inline'; img-src data:; font-src data:";

/** Prévia de uma tela do Style (a sua ou a do adversário), no tamanho da referência e escalada para caber. */
@Component({
  selector: 'app-style-preview',
  standalone: true,
  template: `
    <figure class="style-preview">
      <figcaption class="style-preview__label">{{ label() }}</figcaption>
      <div class="style-preview__frame" #frame [style.aspect-ratio]="width() + ' / ' + height()">
        <iframe
          class="style-preview__iframe"
          sandbox=""
          referrerpolicy="no-referrer"
          [title]="label()"
          [attr.width]="width()"
          [attr.height]="height()"
          [style.width.px]="width()"
          [style.height.px]="height()"
          [style.transform]="'scale(' + scale() + ')'"
          [srcdoc]="document()"
        ></iframe>
      </div>
    </figure>
  `,
  styles: `
    .style-preview { display: grid; gap: 0.3rem; margin: 0; }
    .style-preview__label { font-family: var(--fonte-std); font-size: 0.75rem; color: var(--color-gray); }
    .style-preview__frame {
      position: relative; width: 100%; overflow: hidden; background: #fff;
      border: 1px solid var(--color-brown-second);
    }
    .style-preview__iframe { position: absolute; top: 0; left: 0; border: 0; transform-origin: 0 0; }
  `
})
export class StylePreview {
  private readonly sanitizer = inject(DomSanitizer);

  readonly html = input('');
  readonly width = input(480);
  readonly height = input(360);
  readonly label = input('Prévia');

  private readonly frame = viewChild<ElementRef<HTMLElement>>('frame');
  private readonly frameWidth = signal<number | null>(null);

  /** A tela é renderizada no tamanho real e reduzida para a largura do painel. */
  readonly scale = computed(() => {
    const available = this.frameWidth();
    return available ? Math.min(1, available / this.width()) : 1;
  });

  constructor() {
    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      const destroyRef = inject(DestroyRef);
      afterNextRender(() => {
        const element = this.frame()?.nativeElement;
        if (!element || typeof ResizeObserver === 'undefined') return;
        const observer = new ResizeObserver(entries => this.frameWidth.set(entries[0].contentRect.width));
        observer.observe(element);
        destroyRef.onDestroy(() => observer.disconnect());
      });
    }
  }

  /** O HTML do jogador com a CSP na frente: o navegador aplica a primeira meta de CSP que aparece. */
  readonly document = computed<SafeHtml>(() =>
    this.sanitizer.bypassSecurityTrustHtml(`<meta http-equiv="Content-Security-Policy" content="${PREVIEW_CSP}">` + this.html())
  );
}
