import { TestBed } from '@angular/core/testing';
import { ModeBanner } from './mode-banner';
import { BANNER_HEIGHT, BANNER_SCENES, BANNER_WIDTH, BannerMode } from './mode-banner.scenes';

describe('ModeBanner', () => {
  function render(mode: BannerMode) {
    TestBed.configureTestingModule({ imports: [ModeBanner] });
    const fixture = TestBed.createComponent(ModeBanner);
    fixture.componentRef.setInput('mode', mode);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it.each(['Fit', 'Fix', 'Style', 'Torneio'] as BannerMode[])('draws %s as crisp pixel-art SVG, without images', mode => {
    const el = render(mode);
    const svg = el.querySelector('svg')!;
    expect(svg.getAttribute('shape-rendering')).toBe('crispEdges');
    expect(svg.getAttribute('viewBox')).toBe(`0 0 ${BANNER_WIDTH} ${BANNER_HEIGHT}`);
    expect(el.querySelector('img')).toBeNull();
    const pixels = BANNER_SCENES[mode].layers.reduce((n, l) => n + l.rects.length, 0);
    // O céu + todos os pixels da cena.
    expect(el.querySelectorAll('rect').length).toBe(pixels + 1);
    expect(el.getAttribute('aria-hidden')).toBe('true');
  });

  it('keeps every pixel inside the 48×40 grid', () => {
    for (const scene of Object.values(BANNER_SCENES)) {
      for (const layer of scene.layers) {
        for (const [x, y, w, h] of layer.rects) {
          expect(x).toBeGreaterThanOrEqual(0);
          expect(y).toBeGreaterThanOrEqual(0);
          expect(x + w).toBeLessThanOrEqual(BANNER_WIDTH);
          expect(y + h).toBeLessThanOrEqual(BANNER_HEIGHT);
        }
      }
    }
  });

  it('gives each banner its own sky gradient id', () => {
    const a = render('Fit').querySelector('linearGradient')!.id;
    const fixture = TestBed.createComponent(ModeBanner);
    fixture.componentRef.setInput('mode', 'Fix');
    fixture.detectChanges();
    const b = (fixture.nativeElement as HTMLElement).querySelector('linearGradient')!.id;
    expect(a).not.toBe(b);
  });
});
