import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SPLIT_PREFIX, SplitHandle } from './split-handle';

@Component({
  standalone: true,
  imports: [SplitHandle],
  template: `
    <div class="box" style="--left: 300px">
      <aside class="side" style="width: 300px"></aside>
      <app-split-handle containerSelector=".box" panelSelector=".side" variable="--left" edge="left" [min]="200" [max]="500" storageKey="teste" />
    </div>
  `
})
class Host {}

describe('SplitHandle', () => {
  function render() {
    localStorage.removeItem(SPLIT_PREFIX + 'teste');
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const box = el.querySelector('.box') as HTMLElement;
    const side = el.querySelector('.side') as HTMLElement;
    vi.spyOn(side, 'getBoundingClientRect').mockReturnValue({ width: 300 } as DOMRect);
    const handle = el.querySelector('app-split-handle') as HTMLElement;
    return { fixture, box, handle };
  }

  it('dragging resizes the panel within the limits and remembers the size', () => {
    const { box, handle } = render();
    handle.dispatchEvent(Object.assign(new Event('pointerdown'), { clientX: 300, button: 0 }));
    document.dispatchEvent(Object.assign(new Event('pointermove'), { clientX: 380 }));
    expect(box.style.getPropertyValue('--left')).toBe('380px');
    expect(box.classList).toContain('is-resizing');
    document.dispatchEvent(Object.assign(new Event('pointermove'), { clientX: 2000 }));
    expect(box.style.getPropertyValue('--left')).toBe('500px');
    document.dispatchEvent(new Event('pointerup'));
    expect(box.classList).not.toContain('is-resizing');
    expect(localStorage.getItem(SPLIT_PREFIX + 'teste')).toBe('500');
  });

  it('works with the keyboard and the double click goes back to the default', () => {
    const { box, handle } = render();
    expect(handle.getAttribute('role')).toBe('separator');
    handle.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    expect(box.style.getPropertyValue('--left')).toBe('316px');
    handle.dispatchEvent(new MouseEvent('dblclick'));
    // Sem o valor inline, vale de novo o padrão do CSS da tela.
    expect(box.style.getPropertyValue('--left')).toBe('');
    expect(localStorage.getItem(SPLIT_PREFIX + 'teste')).toBeNull();
  });
});
