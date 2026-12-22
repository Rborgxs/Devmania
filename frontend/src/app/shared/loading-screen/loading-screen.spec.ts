import { TestBed } from '@angular/core/testing';
import { LOADING_SPRITE, LoadingScreen } from './loading-screen';
import { LOADING_TIPS, randomTip } from './loading-tips';

describe('LoadingScreen', () => {
  function render(progress: number | null) {
    TestBed.configureTestingModule({ imports: [LoadingScreen] });
    const fixture = TestBed.createComponent(LoadingScreen);
    fixture.componentRef.setInput('progress', progress);
    fixture.componentRef.setInput('label', 'Abrindo o mapa…');
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('shows the walking character, the label, a random tip and the real progress', () => {
    const { el } = render(0.42);
    expect((el.querySelector('.loading__hero') as HTMLElement).style.backgroundImage).toContain(LOADING_SPRITE);
    expect(el.querySelector('.loading__label')!.textContent).toBe('Abrindo o mapa…');
    expect(LOADING_TIPS).toContain(el.querySelector('.loading__tip')!.textContent);
    const bar = el.querySelector('[role="progressbar"]')!;
    expect(bar.getAttribute('aria-valuenow')).toBe('42');
    expect((el.querySelector('.loading__fill') as HTMLElement).style.width).toBe('42%');
  });

  it('without progress, the bar is indeterminate', () => {
    const { el } = render(null);
    const bar = el.querySelector('[role="progressbar"]')!;
    expect(bar.classList).toContain('loading__bar--indeterminate');
    expect(bar.getAttribute('aria-valuenow')).toBeNull();
  });

  it('picks tips from the list', () => {
    expect(randomTip(() => 0)).toBe(LOADING_TIPS[0]);
    expect(randomTip(() => 0.999)).toBe(LOADING_TIPS[LOADING_TIPS.length - 1]);
  });
});
