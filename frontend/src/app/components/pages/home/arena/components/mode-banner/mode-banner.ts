import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { BANNER_HEIGHT, BANNER_SCENES, BANNER_WIDTH, BannerMode } from './mode-banner.scenes';

let nextId = 0;

// Arte do card de cada modo da Arena, gerada por código (SVG pixel-art). O nome do modo fica no card, por cima do fade.
@Component({
  selector: 'app-mode-banner',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true', '[attr.data-mode]': 'mode()' },
  template: `
    <svg class="banner" [attr.viewBox]="viewBox" preserveAspectRatio="xMidYMid slice" shape-rendering="crispEdges" focusable="false">
      <defs>
        <linearGradient [attr.id]="skyId" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" [attr.stop-color]="scene().sky[0]" />
          <stop offset="1" [attr.stop-color]="scene().sky[1]" />
        </linearGradient>
      </defs>
      <rect x="0" y="0" [attr.width]="width" [attr.height]="height" [attr.fill]="'url(#' + skyId + ')'" />
      @for (layer of scene().layers; track $index) {
        <g [attr.fill]="layer.fill" [attr.class]="layer.cls ?? null">
          @for (r of layer.rects; track $index) {
            <rect [attr.x]="r[0]" [attr.y]="r[1]" [attr.width]="r[2]" [attr.height]="r[3]" />
          }
        </g>
      }
    </svg>
  `,
  styleUrl: './mode-banner.css'
})
export class ModeBanner {
  readonly mode = input.required<BannerMode>();
  readonly scene = computed(() => BANNER_SCENES[this.mode()]);

  readonly width = BANNER_WIDTH;
  readonly height = BANNER_HEIGHT;
  readonly viewBox = `0 0 ${BANNER_WIDTH} ${BANNER_HEIGHT}`;
  // Um id por instância: dois banners na página não dividem o mesmo degradê.
  readonly skyId = `banner-sky-${nextId++}`;
}
