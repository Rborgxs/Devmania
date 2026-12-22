import { Directive, ElementRef, inject, input } from '@angular/core';
import { SfxName, SfxService } from '../../services/sfx';

// Som de hover e de clique num botão; desabilitado fica mudo.
@Directive({
  selector: '[appSfx]',
  standalone: true,
  host: { '(mouseenter)': 'hover()', '(click)': 'click()' }
})
export class SfxDirective {
  private readonly sfx = inject(SfxService);
  private readonly el = inject(ElementRef).nativeElement as HTMLElement;

  // Som do clique; vazio usa o "click" padrão.
  readonly appSfx = input<SfxName | ''>('');

  hover(): void {
    if (!this.disabled()) this.sfx.play('hover');
  }

  click(): void {
    if (!this.disabled()) this.sfx.play(this.appSfx() || 'click');
  }

  private disabled(): boolean {
    return (this.el as HTMLButtonElement).disabled === true || this.el.getAttribute('aria-disabled') === 'true';
  }
}
