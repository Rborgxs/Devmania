import { Component, DestroyRef, PLATFORM_ID, computed, effect, inject, input, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { GameManifestService, SheetDirection, animFrames } from '../../core/game/game-manifest';

// Pausa da pose de repouso entre os ciclos do idle (a mesma do mapa).
const IDLE_PAUSE_MS = 1800;

// Prévia animada de uma folha do manifest (skin, pet ou NPC), de frente e recortada no personagem.
@Component({
  selector: 'app-sheet-preview',
  standalone: true,
  template: `
    <div class="sheet" role="img" [attr.aria-label]="label()" [style.width.px]="box().w" [style.height.px]="box().h"
      [style.background-image]="image()" [style.background-size]="size()" [style.background-position]="position()"></div>
  `,
  styles: `
    :host { display: inline-block; line-height: 0; }
    .sheet { background-repeat: no-repeat; image-rendering: pixelated; }
  `
})
export class SheetPreview {
  readonly sheetId = input.required<string | null>();
  readonly anim = input('idle');
  // Altura do personagem na tela, em px.
  readonly height = input(96);
  readonly label = input('');
  // Linha da folha (baixo, esquerda, direita, cima): nas cenas do duelo, um olha para o outro.
  readonly direction = input<SheetDirection>('baixo');

  private readonly manifest = inject(GameManifestService);
  private readonly frame = signal(0);

  private readonly sheet = computed(() => this.manifest.sheet(this.sheetId()));
  private readonly current = computed(() => {
    const sheet = this.sheet();
    return sheet ? (sheet.anims[this.anim()] ?? sheet.anims['idle'] ?? Object.values(sheet.anims)[0]) : undefined;
  });
  private readonly frames = computed(() => {
    const anim = this.current();
    return anim ? animFrames(anim, this.direction()) : [];
  });

  // Escala para a área opaca (bounds) caber na altura pedida.
  readonly box = computed(() => {
    const sheet = this.sheet();
    if (!sheet) return { w: this.height(), h: this.height(), k: 1 };
    const bounds = sheet.bounds ?? { x: 0, y: 0, w: sheet.frameWidth, h: sheet.frameHeight };
    const k = this.height() / bounds.h;
    return { w: Math.round(bounds.w * k), h: this.height(), k };
  });

  readonly image = computed(() => (this.current() ? `url(${this.current()!.file})` : 'none'));

  readonly size = computed(() => {
    const anim = this.current(), sheet = this.sheet();
    if (!anim || !sheet) return 'auto';
    const k = this.box().k;
    return `${anim.columns * sheet.frameWidth * k}px ${anim.sheetRows * sheet.frameHeight * k}px`;
  });

  readonly position = computed(() => {
    const anim = this.current(), sheet = this.sheet();
    const frames = this.frames();
    if (!anim || !sheet || !frames.length) return '0 0';
    const index = frames[this.frame() % frames.length];
    const k = this.box().k;
    const bounds = sheet.bounds ?? { x: 0, y: 0 };
    const x = ((index % anim.columns) * sheet.frameWidth + bounds.x) * k;
    const y = (Math.floor(index / anim.columns) * sheet.frameHeight + bounds.y) * k;
    return `-${x}px -${y}px`;
  });

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) return;
    void this.manifest.load().catch(() => undefined);
    let timer: ReturnType<typeof setInterval> | undefined;
    let pausedUntil = 0;
    effect(() => {
      const fps = this.current()?.fps ?? 4;
      const idle = this.anim() === 'idle';
      clearInterval(timer);
      timer = setInterval(() => {
        const now = Date.now();
        if (now < pausedUntil) return;
        const next = (this.frame() + 1) % Math.max(this.frames().length, 1);
        this.frame.set(next);
        if (idle && next === 0) pausedUntil = now + IDLE_PAUSE_MS;
      }, 1000 / fps);
    });
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }
}
