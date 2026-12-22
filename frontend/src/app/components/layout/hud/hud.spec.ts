import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Hud } from './hud';

@Component({ standalone: true, imports: [Hud], template: '<app-hud />' })
class Page {}

describe('Hud', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(['masmorra', 'arena', 'mundo', 'guilda', 'configuracoes', 'ligas'].map(path => ({ path, component: Page })))
      ]
    });
  });

  async function at(url: string) {
    const harness = await RouterTestingHarness.create(url);
    harness.detectChanges();
    return harness.routeNativeElement as HTMLElement;
  }

  it('has the five items in order, inside a labelled nav', async () => {
    const el = await at('/masmorra');
    const nav = el.querySelector('nav')!;
    expect(nav.getAttribute('aria-label')).toBe('Navegação principal');
    expect(Array.from(nav.querySelectorAll('a')).map(a => a.textContent!.trim())).toEqual([
      'Masmorra', 'Arena', 'Mapa', 'Guilda', 'Configurações'
    ]);
  });

  it.each([
    ['/masmorra', 'Masmorra'],
    ['/arena', 'Arena'],
    ['/mundo', 'Mapa'],
    ['/guilda', 'Guilda'],
    ['/configuracoes', 'Configurações']
  ])('marks %s as the current page', async (url, label) => {
    const el = await at(url);
    const active = el.querySelectorAll<HTMLAnchorElement>('.hud__item--active');
    expect(active.length).toBe(1);
    expect(active[0].textContent!.trim()).toBe(label);
    expect(active[0].getAttribute('aria-current')).toBe('page');
    expect(el.querySelectorAll('[aria-current="page"]').length).toBe(1);
  });

  it('has no active item outside the five screens', async () => {
    const el = await at('/ligas');
    expect(el.querySelector('.hud__item--active')).toBeNull();
    expect(el.querySelector('[aria-current]')).toBeNull();
  });
});
