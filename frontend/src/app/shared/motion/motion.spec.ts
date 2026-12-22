import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { GSAP_LOADER, Gsap, Motion, MotionService, injectMotion } from './motion';
import { PreferencesService } from '../../services/preferences';

@Component({ standalone: true, template: '<div class="box"></div>' })
class Host {
  readonly motion: Motion = injectMotion();
}

describe('Motion', () => {
  function setup() {
    const revert = vi.fn();
    const add = vi.fn((fn: () => void) => fn());
    const fake = { context: vi.fn(() => ({ add, revert })) } as unknown as Gsap;
    const loader = vi.fn(() => Promise.resolve(fake));
    TestBed.configureTestingModule({ imports: [Host], providers: [{ provide: GSAP_LOADER, useValue: loader }] });
    return { fake, loader, revert, prefs: TestBed.inject(PreferencesService) };
  }

  it('runs inside a gsap context on the host and reverts it when the component goes away', async () => {
    const { fake, revert, prefs } = setup();
    prefs.set('reduceMotion', false);
    const fixture = TestBed.createComponent(Host);
    const seen: HTMLElement[] = [];
    expect(await fixture.componentInstance.motion.run((g, host) => seen.push(host))).toBe(true);
    expect(seen).toEqual([fixture.nativeElement]);
    expect(fake.context).toHaveBeenCalledTimes(1);
    fixture.destroy();
    expect(revert).toHaveBeenCalled();
  });

  it('never loads gsap with reduce motion on', async () => {
    const { loader, prefs } = setup();
    prefs.set('reduceMotion', true);
    const fixture = TestBed.createComponent(Host);
    const fn = vi.fn();
    expect(await fixture.componentInstance.motion.run(fn)).toBe(false);
    expect(await TestBed.inject(MotionService).load()).toBeNull();
    expect(loader).not.toHaveBeenCalled();
    expect(fn).not.toHaveBeenCalled();
  });
});
