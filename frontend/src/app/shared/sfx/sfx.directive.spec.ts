import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SfxDirective } from './sfx.directive';
import { SfxService } from '../../services/sfx';

@Component({
  standalone: true,
  imports: [SfxDirective],
  template: `<button appSfx class="a">A</button><button appSfx="submit" class="b">B</button><button appSfx disabled class="c">C</button>`
})
class Host {}

describe('SfxDirective', () => {
  it('plays hover and click, its own click sound, and nothing when disabled', () => {
    TestBed.configureTestingModule({ imports: [Host] });
    const play = vi.spyOn(TestBed.inject(SfxService), 'play').mockImplementation(() => undefined);
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    el.querySelector('.a')!.dispatchEvent(new MouseEvent('mouseenter'));
    (el.querySelector('.a') as HTMLButtonElement).click();
    (el.querySelector('.b') as HTMLButtonElement).click();
    el.querySelector('.c')!.dispatchEvent(new MouseEvent('mouseenter'));
    el.querySelector('.c')!.dispatchEvent(new MouseEvent('click'));

    expect(play.mock.calls.map(c => c[0])).toEqual(['hover', 'click', 'submit']);
  });
});
