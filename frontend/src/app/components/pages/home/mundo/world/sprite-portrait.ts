import { Component, ElementRef, PLATFORM_ID, effect, inject, input, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ItemSlot } from '../../../../../core/api/shop.models';
import { drawBodySheet, drawItemSheet, drawPetSheet } from './placeholder-art';
import { AVATAR_FRAME, PET_FRAME } from './world-logic';

/** Uma camada do retrato: o corpo, um item (com o slot) ou um pet. */
export type PortraitLayer = { kind: 'body' } | { kind: 'item'; itemId: number; slot: ItemSlot } | { kind: 'pet'; itemId: number };

export function layerUrl(layer: PortraitLayer): string {
  switch (layer.kind) {
    case 'body':
      return 'assets/avatar/corpo.png';
    case 'item':
      return `assets/avatar/itens/${layer.itemId}.png`;
    case 'pet':
      return `assets/pets/${layer.itemId}.png`;
  }
}

/**
 * Retrato parado (primeiro quadro, virado para SE) do avatar em camadas ou de um pet (seção 13.3):
 * as folhas são desenhadas uma por cima da outra num canvas. Arte que ainda não existe vira a arte
 * provisória, a mesma do mapa.
 */
@Component({
  selector: 'app-sprite-portrait',
  standalone: true,
  template: `<canvas #canvas class="sprite-portrait" [attr.width]="frame()" [attr.height]="frame()" [attr.aria-label]="label()" role="img"></canvas>`,
  styles: `
    :host { display: inline-block; }
    .sprite-portrait { width: var(--portrait-size, 96px); height: var(--portrait-size, 96px); image-rendering: pixelated; }
  `
})
export class SpritePortrait {
  readonly layers = input<PortraitLayer[]>([]);
  readonly label = input('Retrato');

  private readonly canvas = viewChild<ElementRef<HTMLCanvasElement>>('canvas');
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private drawing = 0;

  readonly frame = () => (this.layers().every(l => l.kind === 'pet') ? PET_FRAME : AVATAR_FRAME);

  constructor() {
    effect(() => {
      const layers = this.layers();
      const canvas = this.canvas()?.nativeElement;
      if (this.browser && canvas) void this.draw(canvas, layers);
    });
  }

  private async draw(canvas: HTMLCanvasElement, layers: PortraitLayer[]): Promise<void> {
    const ticket = ++this.drawing;
    const sources = await Promise.all(layers.map(layer => this.source(layer)));
    const ctx = canvas.getContext('2d');
    if (!ctx || ticket !== this.drawing) return;
    const size = this.frame();
    ctx.clearRect(0, 0, size, size);
    ctx.imageSmoothingEnabled = false;
    for (const source of sources) {
      ctx.drawImage(source, 0, 0, size, size, 0, 0, size, size);
    }
  }

  /** A folha real, ou a provisória desenhada num canvas fora da tela. */
  private source(layer: PortraitLayer): Promise<CanvasImageSource> {
    return new Promise(resolve => {
      const image = new Image();
      image.onload = () => resolve(image);
      image.onerror = () => resolve(placeholder(layer));
      image.src = layerUrl(layer);
    });
  }
}

function placeholder(layer: PortraitLayer): HTMLCanvasElement {
  const frame = layer.kind === 'pet' ? PET_FRAME : AVATAR_FRAME;
  const canvas = document.createElement('canvas');
  canvas.width = frame * 8;
  canvas.height = frame * 8;
  const ctx = canvas.getContext('2d');
  if (ctx) {
    if (layer.kind === 'body') drawBodySheet(ctx);
    else if (layer.kind === 'item') drawItemSheet(ctx, layer.slot, layer.itemId);
    else drawPetSheet(ctx, layer.itemId);
  }
  return canvas;
}
