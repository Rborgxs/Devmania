import { TestBed } from '@angular/core/testing';
import { LayoutService } from './layout';

describe('LayoutService', () => {
  it('hides and shows the HUD', () => {
    const layout = TestBed.inject(LayoutService);
    expect(layout.hudHidden()).toBe(false);
    layout.hideHud();
    expect(layout.hudHidden()).toBe(true);
    layout.showHud();
    expect(layout.hudHidden()).toBe(false);
  });
});
